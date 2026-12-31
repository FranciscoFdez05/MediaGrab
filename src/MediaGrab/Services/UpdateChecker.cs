using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MediaGrab.Models;

namespace MediaGrab.Services;

/// <summary>
/// Consulta en GitHub si hay una versión más reciente de MediaGrab. De instalarla se encarga <see cref="AppUpdater"/>.
/// </summary>
internal static class UpdateChecker
{
    private const string LatestReleaseApi = "https://api.github.com/repos/FranciscoFdez05/MediaGrab/releases/latest";

    /// <summary>Devuelve la versión publicada si es posterior a la actual, o null si ya está al día.</summary>
    /// <exception cref="HttpRequestException">No se pudo consultar GitHub.</exception>
    public static async Task<AppRelease> FindNewerAsync(Version current, CancellationToken cancellationToken = default)
    {
        using HttpClient client = new() { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("MediaGrab");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

        string json;
        try
        {
            json = await client.GetStringAsync(LatestReleaseApi, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new HttpRequestException("GitHub no responde.", ex);
        }

        return SelectNewer(json, current);
    }

    internal static AppRelease SelectNewer(string json, Version current)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);

            return document.RootElement.TryGetProperty("tag_name", out JsonElement tag)
                && TryParseTag(tag.GetString(), out Version latest)
                && latest > Normalize(current)
                    ? new AppRelease(latest, ReadAssets(document.RootElement))
                    : null;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private static List<ReleaseAsset> ReadAssets(JsonElement release)
    {
        List<ReleaseAsset> assets = [];

        if (release.TryGetProperty("assets", out JsonElement list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in list.EnumerateArray())
            {
                string name = ReadString(item, "name");
                string url = ReadString(item, "browser_download_url");
                string digest = ReadString(item, "digest");

                if (name != null && url != null)
                {
                    const string prefix = "sha256:";
                    bool hasHash = digest?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) == true;
                    assets.Add(new ReleaseAsset(name, url, hasHash ? digest[prefix.Length..] : null));
                }
            }
        }

        return assets;
    }

    private static string ReadString(JsonElement element, string property)
    {
        return element.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    /// <summary>Acepta etiquetas con y sin "v" (p.ej. "v1.3.0" o "1.3").</summary>
    internal static bool TryParseTag(string tag, out Version version)
    {
        bool valid = Version.TryParse((tag ?? string.Empty).Trim().TrimStart('v', 'V'), out Version parsed);
        version = valid ? Normalize(parsed) : null;
        return valid;
    }

    // Version trata las partes que faltan como -1, así que "1.3" sería anterior a "1.3.0".
    private static Version Normalize(Version version) => new(version.Major, version.Minor, Math.Max(version.Build, 0));
}
