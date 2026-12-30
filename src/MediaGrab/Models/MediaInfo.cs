using System;
using System.Collections.Generic;

namespace MediaGrab.Models;

/// <summary>
/// Información de un enlace obtenida sin descargarlo: un vídeo o una lista de reproducción.
/// </summary>
internal sealed class MediaInfo
{
    public string Title { get; init; }

    public string Uploader { get; init; }

    public TimeSpan? Duration { get; init; }

    public string ThumbnailUrl { get; init; }

    /// <summary>Resoluciones disponibles, de mayor a menor. Vacío si el sitio no informa de ellas.</summary>
    public IReadOnlyList<int> Heights { get; init; } = [];

    public bool IsPlaylist { get; init; }

    /// <summary>
    /// Vídeos de la lista. Vacío si no es una lista o si sus vídeos no tienen un enlace propio
    /// (en ese caso solo se puede descargar entera).
    /// </summary>
    public IReadOnlyList<PlaylistEntry> Entries { get; init; } = [];

    /// <summary>Número de vídeos de la lista.</summary>
    public int EntryCount { get; init; }
}

internal sealed record PlaylistEntry(string Url, string Title);
