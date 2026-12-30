using System;
using System.Globalization;

namespace MediaGrab.Models;

/// <summary>
/// Fragmento de un vídeo. <see cref="End"/> es null cuando llega hasta el final.
/// </summary>
internal sealed record TimeSection(TimeSpan Start, TimeSpan? End)
{
    public TimeSpan? Duration => End - Start;

    /// <summary>
    /// Interpreta los textos de inicio y fin ("90", "1:30" o "1:02:03"). Con los dos vacíos no hay fragmento
    /// (<paramref name="section"/> es null). Devuelve false, con el motivo, si no son válidos.
    /// </summary>
    public static bool TryCreate(string startText, string endText, out TimeSection section, out string error)
    {
        section = null;
        error = null;

        TimeSpan start = TimeSpan.Zero;
        TimeSpan? end = null;

        if (!string.IsNullOrWhiteSpace(startText) && !TryParseTime(startText, out start))
        {
            error = "El inicio del fragmento no es válido. Usa, por ejemplo, 1:30 o 1:02:03.";
            return false;
        }

        if (!string.IsNullOrWhiteSpace(endText))
        {
            if (!TryParseTime(endText, out TimeSpan parsedEnd))
            {
                error = "El fin del fragmento no es válido. Usa, por ejemplo, 1:30 o 1:02:03.";
                return false;
            }

            if (parsedEnd <= start)
            {
                error = "El fin del fragmento debe ser posterior al inicio.";
                return false;
            }

            end = parsedEnd;
        }

        if (start > TimeSpan.Zero || end.HasValue)
        {
            section = new TimeSection(start, end);
        }

        return true;
    }

    /// <summary>Acepta segundos, minutos:segundos u horas:minutos:segundos.</summary>
    public static bool TryParseTime(string text, out TimeSpan time)
    {
        time = TimeSpan.Zero;
        string[] parts = (text ?? string.Empty).Trim().Split(':');

        if (parts.Length > 3)
        {
            return false;
        }

        long seconds = 0;
        for (int i = 0; i < parts.Length; i++)
        {
            // Solo la primera parte puede pasar de 59 (p.ej. "90" o "75:00").
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out int value) ||
                value > 359999 || (i > 0 && value > 59))
            {
                return false;
            }

            seconds = seconds * 60 + value;
        }

        time = TimeSpan.FromSeconds(seconds);
        return true;
    }

    /// <summary>Formato de yt-dlp para --download-sections, p.ej. "*90-120" o "*90-inf".</summary>
    public string ToYtDlpRange()
    {
        return $"*{Seconds(Start)}-{(End.HasValue ? Seconds(End.Value) : "inf")}";
    }

    /// <summary>Texto apto para un nombre de archivo, p.ej. "1m30s-2m00s".</summary>
    public string ToFileNameText()
    {
        return $"{Describe(Start)}-{(End.HasValue ? Describe(End.Value) : "fin")}";
    }

    private static string Seconds(TimeSpan time) => ((long)time.TotalSeconds).ToString(CultureInfo.InvariantCulture);

    private static string Describe(TimeSpan time)
    {
        return time.TotalHours >= 1
            ? $"{(int)time.TotalHours}h{time.Minutes:00}m{time.Seconds:00}s"
            : $"{time.Minutes}m{time.Seconds:00}s";
    }
}
