using System;
using System.Collections.Generic;
using System.Linq;

namespace MediaGrab.Infrastructure;

/// <summary>
/// Reconoce enlaces en textos y distingue los de listas de reproducción de YouTube.
/// </summary>
internal static class WebLinks
{
    public static bool IsWebUrl(string text)
    {
        return !string.IsNullOrEmpty(text)
            && !text.Any(char.IsWhiteSpace)
            && Uri.TryCreate(text, UriKind.Absolute, out Uri uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    /// <summary>Devuelve los enlaces de un texto, separados por espacios o líneas, sin repetir.</summary>
    public static IReadOnlyList<string> Extract(string text)
    {
        return (text ?? string.Empty)
            .Split((char[])null, StringSplitOptions.RemoveEmptyEntries)
            .Where(IsWebUrl)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>True si es un vídeo de YouTube abierto desde una lista (watch?v=...&amp;list=...).</summary>
    public static bool IsVideoInPlaylist(string url)
    {
        if (!TryGetYouTubeUri(url, out Uri uri))
        {
            return false;
        }

        string list = QueryValue(uri, "list");
        bool isVideo = uri.Host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase)
            ? uri.AbsolutePath.Length > 1
            : QueryValue(uri, "v") != null;

        // Las listas "RD..." son mezclas automáticas sin fin: no tiene sentido ofrecer descargarlas enteras.
        return isVideo && list != null && !list.StartsWith("RD", StringComparison.Ordinal);
    }

    /// <summary>True si es la página de una lista de YouTube (playlist?list=...).</summary>
    public static bool IsPlaylistPage(string url)
    {
        return TryGetYouTubeUri(url, out Uri uri)
            && uri.AbsolutePath.TrimEnd('/').Equals("/playlist", StringComparison.OrdinalIgnoreCase)
            && QueryValue(uri, "list") != null;
    }

    private static bool TryGetYouTubeUri(string url, out Uri uri)
    {
        uri = null;

        if (!IsWebUrl(url))
        {
            return false;
        }

        uri = new Uri(url);
        string host = uri.Host;

        return host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase)
            || host.Equals("youtube.com", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".youtube.com", StringComparison.OrdinalIgnoreCase);
    }

    private static string QueryValue(Uri uri, string name)
    {
        foreach (string pair in uri.Query.TrimStart('?').Split('&'))
        {
            int separator = pair.IndexOf('=');

            if (separator > 0 && separator < pair.Length - 1 && pair[..separator] == name)
            {
                return Uri.UnescapeDataString(pair[(separator + 1)..]);
            }
        }

        return null;
    }
}
