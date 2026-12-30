using System;

namespace MediaGrab.Models;

internal enum DownloadFormat
{
    Mp4,
    Mp3
}

internal sealed record DownloadRequest
{
    public DownloadRequest(string url, string destinationFolder, DownloadFormat format, int quality)
    {
        Url = url;
        DestinationFolder = destinationFolder;
        Format = format;
        Quality = quality;
    }

    public string Url { get; init; }

    public string DestinationFolder { get; init; }

    public DownloadFormat Format { get; init; }

    /// <summary>
    /// Altura máxima del vídeo en píxeles (MP4) o bitrate en kbps (MP3). 0 significa la mejor disponible.
    /// </summary>
    public int Quality { get; init; }

    /// <summary>Prefiere H.264 y AAC, que abren casi todos los reproductores y televisores.</summary>
    public bool PreferCompatible { get; init; }

    /// <summary>Guarda título, autor, etc. en el archivo y, en los MP3, también la carátula.</summary>
    public bool EmbedMetadata { get; init; }

    /// <summary>Idiomas de los subtítulos separados por comas (p.ej. "es,en"), o vacío para no descargarlos.</summary>
    public string SubtitleLanguages { get; init; } = string.Empty;

    /// <summary>Navegador del que leer las cookies (p.ej. "firefox"), o vacío para no usarlas.</summary>
    public string CookiesBrowser { get; init; } = string.Empty;

    /// <summary>Fragmento que se quiere descargar, o null para descargarlo entero.</summary>
    public TimeSection Section { get; init; }

    /// <summary>True para descargar la lista completa cuando el enlace es de un vídeo dentro de una lista.</summary>
    public bool WholePlaylist { get; init; }

    public string FormatName => Format == DownloadFormat.Mp3 ? "MP3" : "MP4";

    /// <summary>
    /// Los subtítulos solo se descargan con vídeo completo: yt-dlp no los recorta,
    /// así que en un fragmento quedarían desfasados.
    /// </summary>
    public bool WantsSubtitles =>
        Format == DownloadFormat.Mp4 && Section == null && !string.IsNullOrEmpty(SubtitleLanguages);
}

/// <summary>
/// Estado de la descarga notificado a la interfaz.
/// </summary>
internal struct DownloadProgress
{
    public DownloadProgress(int percent, string status, string title = null)
    {
        Percent = percent;
        Status = status;
        Title = title;
    }

    /// <summary>Porcentaje global (0-100), o -1 si aún no se conoce.</summary>
    public int Percent { get; }

    public string Status { get; }

    /// <summary>Título del archivo que se está descargando, o null si aún no se conoce.</summary>
    public string Title { get; }
}

internal sealed class DownloadResult
{
    private DownloadResult(bool success, string filePath, string message)
    {
        Success = success;
        FilePath = filePath;
        Message = message ?? string.Empty;
    }

    public bool Success { get; }

    /// <summary>Ruta del archivo final, o null si no se conoce.</summary>
    public string FilePath { get; }

    /// <summary>Resumen de errores de yt-dlp cuando la descarga falla.</summary>
    public string Message { get; }

    public static DownloadResult Completed(string filePath) => new DownloadResult(true, filePath, null);

    public static DownloadResult Failed(string message) => new DownloadResult(false, null, message);
}
