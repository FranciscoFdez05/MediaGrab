using System;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace MediaGrab.UI;

/// <summary>
/// Descarga la miniatura de la vista previa.
/// </summary>
internal static class ThumbnailLoader
{
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(15),
        MaxResponseContentBufferSize = 5 * 1024 * 1024
    };

    /// <summary>Devuelve la imagen, o null si no se puede obtener: la vista previa sirve igual sin ella.</summary>
    public static async Task<Image> LoadAsync(string url, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(url))
        {
            return null;
        }

        try
        {
            byte[] data = await Client.GetByteArrayAsync(url, cancellationToken).ConfigureAwait(false);

            using MemoryStream stream = new(data);
            using Image image = Image.FromStream(stream);

            // La copia no depende del flujo, que se cierra al salir.
            return new Bitmap(image);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or ArgumentException or ExternalException)
        {
            return null;
        }
    }
}
