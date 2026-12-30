using System;

namespace MediaGrab.Models;

/// <summary>
/// Descarga terminada, tal como se guarda en el historial.
/// </summary>
internal sealed class HistoryEntry
{
    public DateTime Date { get; set; }

    public string Title { get; set; }

    public string Url { get; set; }

    public DownloadFormat Format { get; set; }

    public int Quality { get; set; }

    /// <summary>Archivo descargado o, si no se conoce, la carpeta de destino.</summary>
    public string FilePath { get; set; }
}
