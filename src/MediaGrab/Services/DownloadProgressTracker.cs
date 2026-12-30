using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using MediaGrab.Models;

namespace MediaGrab.Services;

/// <summary>
/// Interpreta la salida de yt-dlp (ejecutado con --newline) y la convierte en un progreso global.
/// </summary>
/// <remarks>
/// Una descarga MP4 puede bajar vídeo y audio por separado antes de unirlos, así que se reparte
/// en varias etapas; cada línea "[download] Destination:" marca el inicio de una nueva.
/// No es seguro para hilos: quien lo use debe serializar las llamadas a <see cref="Process"/>.
/// </remarks>
internal sealed class DownloadProgressTracker
{
    // p.ej. "[download]  42.3% of ~ 12.34MiB at  1.23MiB/s ETA 00:10 (frag 3/20)"
    private static readonly Regex ProgressLine = new Regex(
        @"^\[download\]\s+(?<percent>\d{1,3}(?:[.,]\d+)?)%" +
        @"(?:.*?\bat\s+(?<speed>\S+))?" +
        @"(?:.*?\bETA\s+(?<eta>\S+))?",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // p.ej. "[info] aqz-KE-bpKQ: Downloading 1 format(s): 401+258" (vídeo y audio por separado).
    private static readonly Regex FormatsLine = new Regex(
        @"^\[info\].*\bDownloading \d+ format\(s\):\s*(?<formats>\S+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // Sufijo de formato que yt-dlp añade a los archivos intermedios, p.ej. "Título.f401.mp4".
    private static readonly Regex FormatSuffix = new Regex(@"\.f[\w-]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // p.ej. "[download] Downloading item 3 of 12" (listas de reproducción).
    private static readonly Regex PlaylistItemLine = new Regex(
        @"^\[download\] Downloading item (?<index>\d+) of (?<count>\d+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // Progreso de ffmpeg al descargar un fragmento, p.ej. "frame=  13 ... time=00:00:02.30 bitrate=...".
    private static readonly Regex FfmpegTime = new Regex(
        @"\btime=(?<h>\d+):(?<m>\d\d):(?<s>\d\d(?:\.\d+)?)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // Lo que YtDlpDownloader añade al título en el nombre: " [id] 1080p (compatible) (0m10s-0m20s)".
    private static readonly Regex NameSuffix = new Regex(
        @"\s\[[^\[\]]+\](?: \d+p| \d+kbps)?(?: \([^()]*\))*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly string[] SubtitleExtensions = { ".vtt", ".srt", ".ass", ".ttml", ".srv1", ".srv2", ".srv3", ".json3", ".lrc" };

    private const string DestinationPrefix = "[download] Destination:";

    private readonly string formatName;
    private readonly TimeSection section;
    private readonly int initialStages;
    private int currentStage;
    private int totalStages;
    private int itemIndex = 1;
    private int itemCount = 1;
    private bool downloadingSubtitles;
    private int percent = -1;
    private string status;
    private string title;

    public DownloadProgressTracker(DownloadRequest request)
    {
        formatName = request.FormatName;
        section = request.Section;

        // Un fragmento lo descarga ffmpeg de una vez, con vídeo y audio juntos.
        initialStages = request.Format == DownloadFormat.Mp3 || section != null ? 1 : 2;
        totalStages = initialStages;
    }

    /// <summary>
    /// Procesa una línea de salida. Devuelve el nuevo estado si ha cambiado, o null en caso contrario.
    /// </summary>
    public DownloadProgress? Process(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        line = line.Trim();

        Match item = PlaylistItemLine.Match(line);
        if (item.Success &&
            int.TryParse(item.Groups["index"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int index) &&
            int.TryParse(item.Groups["count"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int count))
        {
            itemCount = Math.Max(count, 1);
            itemIndex = Math.Clamp(index, 1, itemCount);
            currentStage = 0;
            totalStages = initialStages;
            downloadingSubtitles = false;
            return Update(ItemPercent(0), "Obteniendo información del vídeo...");
        }

        // yt-dlp anuncia cuántos archivos va a bajar: sustituye a la estimación inicial
        // (muchos sitios sirven vídeo y audio en un solo archivo aunque se pida MP4).
        Match formats = FormatsLine.Match(line);
        if (formats.Success)
        {
            totalStages = section != null ? 1 : currentStage + formats.Groups["formats"].Value.Split('+').Length;
            return Update(percent, "Obteniendo información del vídeo...");
        }

        if (line.StartsWith(DestinationPrefix, StringComparison.OrdinalIgnoreCase))
        {
            string path = line.Substring(DestinationPrefix.Length).Trim();

            // Los subtítulos son diminutos: contarlos como una etapa más falsearía el progreso.
            downloadingSubtitles = Array.Exists(SubtitleExtensions, extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
            if (downloadingSubtitles)
            {
                return Update(percent, "Descargando subtítulos...");
            }

            currentStage++;
            totalStages = Math.Max(totalStages, currentStage);
            title = TitleFromPath(path) ?? title;
            return Update(percent, "Descargando...");
        }

        if (line.StartsWith("[download]", StringComparison.OrdinalIgnoreCase) &&
            line.EndsWith("has already been downloaded", StringComparison.OrdinalIgnoreCase))
        {
            return Update(ItemPercent(100), "El archivo ya estaba descargado.");
        }

        Match match = ProgressLine.Match(line);
        if (match.Success)
        {
            return downloadingSubtitles ? null : HandleProgressLine(match);
        }

        Match time = FfmpegTime.Match(line);
        if (time.Success && section != null)
        {
            return HandleSectionProgress(time);
        }

        if (line.StartsWith("[Merger]", StringComparison.OrdinalIgnoreCase))
        {
            return Update(percent, "Uniendo vídeo y audio...");
        }

        if (line.StartsWith("[ExtractAudio]", StringComparison.OrdinalIgnoreCase))
        {
            return Update(percent, $"Convirtiendo a {formatName}...");
        }

        if (line.StartsWith("[Fixup", StringComparison.OrdinalIgnoreCase))
        {
            return Update(percent, "Procesando archivo...");
        }

        // Antes de la primera descarga, yt-dlp está consultando la página del vídeo.
        if (currentStage == 0 && line.StartsWith("[", StringComparison.Ordinal))
        {
            return Update(percent, "Obteniendo información del vídeo...");
        }

        return null;
    }

    private DownloadProgress? HandleProgressLine(Match match)
    {
        if (!double.TryParse(
                match.Groups["percent"].Value.Replace(',', '.'),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out double stagePercent))
        {
            return null;
        }

        // Sin línea de destino previa (por ejemplo al reanudar) se cuenta igualmente la primera etapa.
        int stage = Math.Max(currentStage, 1);
        int total = Math.Max(totalStages, stage);
        int overall = ItemPercent(((stage - 1) * 100.0 + Math.Min(stagePercent, 100.0)) / total);

        return Update(overall, DescribeTransfer(overall, match.Groups["speed"].Value, match.Groups["eta"].Value));
    }

    private DownloadProgress? HandleSectionProgress(Match time)
    {
        // Sin fin definido no se sabe cuánto falta, así que solo se indica que está en marcha.
        if (section.Duration is not { TotalSeconds: > 0 } duration)
        {
            return Update(percent, "Descargando fragmento...");
        }

        double seconds = double.Parse(time.Groups["h"].Value, CultureInfo.InvariantCulture) * 3600
            + double.Parse(time.Groups["m"].Value, CultureInfo.InvariantCulture) * 60
            + double.Parse(time.Groups["s"].Value, CultureInfo.InvariantCulture);

        int overall = ItemPercent(Math.Min(seconds / duration.TotalSeconds, 1) * 100);
        return Update(overall, $"{overall}% · recortando");
    }

    /// <summary>Convierte el porcentaje del vídeo actual en el de toda la lista.</summary>
    private int ItemPercent(double value)
    {
        return (int)Math.Round(((itemIndex - 1) * 100.0 + value) / itemCount);
    }

    private static string DescribeTransfer(int overall, string speed, string eta)
    {
        // Texto corto: la etiqueta de estado es estrecha y la barra ya indica que se descarga.
        StringBuilder builder = new StringBuilder($"{overall}%");

        if (IsKnown(speed))
        {
            builder.Append(" · ").Append(speed);
        }

        if (IsKnown(eta))
        {
            builder.Append(" · quedan ").Append(eta);
        }

        return builder.ToString();
    }

    private static bool IsKnown(string value)
    {
        return !string.IsNullOrEmpty(value) && !value.StartsWith("Unknown", StringComparison.OrdinalIgnoreCase);
    }

    private DownloadProgress? Update(int newPercent, string newStatus)
    {
        // La barra nunca retrocede aunque el porcentaje de una etapa nueva empiece de cero.
        newPercent = Math.Max(percent, Math.Min(100, newPercent));

        if (newPercent == percent && newStatus == status)
        {
            return null;
        }

        percent = newPercent;
        status = newStatus;

        return new DownloadProgress(percent, status, title);
    }

    private static string TitleFromPath(string path)
    {
        try
        {
            string name = Path.GetFileNameWithoutExtension(path);
            return string.IsNullOrWhiteSpace(name)
                ? null
                : NameSuffix.Replace(FormatSuffix.Replace(name, string.Empty), string.Empty);
        }
        catch (ArgumentException)
        {
            // Ruta con caracteres no válidos: no es grave, simplemente no se muestra el título.
            return null;
        }
    }
}
