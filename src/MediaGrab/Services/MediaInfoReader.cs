using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MediaGrab.Infrastructure;
using MediaGrab.Models;

namespace MediaGrab.Services;

/// <summary>
/// Pide a yt-dlp la información de un enlace (título, duración, calidades o vídeos de una lista) sin descargarlo.
/// </summary>
internal static class MediaInfoReader
{
    /// <summary>Por debajo de esta altura los formatos son miniaturas animadas o previsualizaciones.</summary>
    private const int MinimumHeight = 100;

    private const int PreferredThumbnailWidth = 320;

    /// <exception cref="MediaInfoException">yt-dlp no pudo leer el enlace.</exception>
    public static async Task<MediaInfo> ReadAsync(
        YtDlpCommand command, string url, bool wholePlaylist, string cookiesBrowser, CancellationToken cancellationToken)
    {
        ProcessResult result = await ProcessRunner.RunAsync(
            command.Executable,
            command.WithArguments(BuildArguments(url, wholePlaylist, cookiesBrowser)),
            cancellationToken: cancellationToken).ConfigureAwait(false);

        // El JSON ocupa una sola línea; el resto de la salida son avisos.
        string json = result.Output.Split('\n').LastOrDefault(line => line.StartsWith('{'));

        if (!result.Succeeded || json == null)
        {
            throw new MediaInfoException(YtDlpDownloader.SummarizeErrors(result));
        }

        try
        {
            return Parse(json);
        }
        catch (JsonException ex)
        {
            throw new MediaInfoException("No se entiende la respuesta de yt-dlp: " + ex.Message);
        }
    }

    internal static string[] BuildArguments(string url, bool wholePlaylist, string cookiesBrowser)
    {
        List<string> arguments =
        [
            "--dump-single-json", "--flat-playlist", "--no-warnings", "--encoding", "utf-8",
            wholePlaylist ? "--yes-playlist" : "--no-playlist"
        ];

        if (!string.IsNullOrEmpty(cookiesBrowser))
        {
            arguments.AddRange(["--cookies-from-browser", cookiesBrowser]);
        }

        arguments.AddRange(["--", url]);
        return arguments.ToArray();
    }

    internal static MediaInfo Parse(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        string title = GetString(root, "title") ?? GetString(root, "id") ?? "Sin título";
        string uploader = GetString(root, "uploader") ?? GetString(root, "channel");
        string thumbnail = ChooseThumbnail(root);

        if (root.TryGetProperty("entries", out JsonElement entries) && entries.ValueKind == JsonValueKind.Array)
        {
            JsonElement[] items = entries.EnumerateArray().Where(entry => entry.ValueKind == JsonValueKind.Object).ToArray();

            return new MediaInfo
            {
                Title = title,
                Uploader = uploader,
                ThumbnailUrl = thumbnail ?? items.Select(ChooseThumbnail).FirstOrDefault(url => url != null),
                IsPlaylist = true,
                EntryCount = items.Length,
                Entries = ReadEntries(items)
            };
        }

        double? duration = GetNumber(root, "duration");

        return new MediaInfo
        {
            Title = title,
            Uploader = uploader,
            ThumbnailUrl = thumbnail,
            Duration = duration > 0 && duration < TimeSpan.MaxValue.TotalSeconds ? TimeSpan.FromSeconds(duration.Value) : null,
            Heights = ReadHeights(root)
        };
    }

    private static PlaylistEntry[] ReadEntries(JsonElement[] items)
    {
        List<PlaylistEntry> result = [];

        foreach (JsonElement item in items)
        {
            // Solo las entradas de tipo "url" se pueden descargar por separado; las demás dependen de la página.
            string type = GetString(item, "_type");
            string url = GetString(item, "url");

            if (type is not ("url" or "url_transparent") || !WebLinks.IsWebUrl(url))
            {
                return [];
            }

            result.Add(new PlaylistEntry(url, GetString(item, "title") ?? url));
        }

        return result.DistinctBy(entry => entry.Url).ToArray();
    }

    private static int[] ReadHeights(JsonElement root)
    {
        if (!root.TryGetProperty("formats", out JsonElement formats) || formats.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return formats.EnumerateArray()
            .Where(format => GetString(format, "vcodec") != "none")
            .Select(format => (int)(GetNumber(format, "height") ?? 0))
            .Where(height => height >= MinimumHeight)
            .Distinct()
            .OrderByDescending(height => height)
            .ToArray();
    }

    /// <summary>Elige una miniatura JPG o PNG (Windows Forms no abre WebP) de tamaño parecido al que se muestra.</summary>
    private static string ChooseThumbnail(JsonElement element)
    {
        List<(string Url, double Width)> candidates = [];

        if (element.TryGetProperty("thumbnails", out JsonElement thumbnails) && thumbnails.ValueKind == JsonValueKind.Array)
        {
            candidates.AddRange(thumbnails.EnumerateArray()
                .Where(thumbnail => thumbnail.ValueKind == JsonValueKind.Object)
                .Select(thumbnail => (GetString(thumbnail, "url"), GetNumber(thumbnail, "width") ?? 0)));
        }

        candidates.Add((GetString(element, "thumbnail"), 0));

        return candidates
            .Where(candidate => WebLinks.IsWebUrl(candidate.Url) && IsSupportedImage(candidate.Url))
            .OrderBy(candidate => candidate.Width > 0 ? Math.Abs(candidate.Width - PreferredThumbnailWidth) : double.MaxValue)
            .Select(candidate => candidate.Url)
            .FirstOrDefault();
    }

    private static bool IsSupportedImage(string url)
    {
        return !new Uri(url).AbsolutePath.EndsWith(".webp", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetString(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private static double? GetNumber(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number
            ? value.GetDouble()
            : null;
    }
}

internal sealed class MediaInfoException(string message) : Exception(message);
