using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using MediaGrab.Models;

namespace MediaGrab.Services;

internal enum InstallKind
{
    /// <summary>No se puede sustituir desde la app: compilación de desarrollo, winget o carpeta protegida.</summary>
    Unsupported,
    Installer,
    Portable
}

/// <summary>
/// Descarga la versión nueva de MediaGrab y la pone en lugar de la actual. Windows no deja sobrescribir un .exe
/// en uso, así que el cambio lo hace otro proceso cuando la app se cierra: el instalador o el portable nuevo.
/// </summary>
internal static class AppUpdater
{
    /// <summary>
    /// Argumento con el que la versión actual abre el portable nuevo, seguido de la ruta que debe sustituir y del
    /// proceso al que esperar. Lo interpreta la versión nueva: no debe cambiar entre versiones.
    /// </summary>
    private const string ApplyArgument = "--apply-update";

    private const string DownloadUrlPrefix = "https://github.com/FranciscoFdez05/MediaGrab/releases/download/";

    /// <summary>Tiempo máximo sin recibir datos antes de dar la descarga por perdida.</summary>
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(30);

    private static readonly string UpdatesFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MediaGrab", "Updates");

    /// <summary>Averigua cómo está instalado el ejecutable indicado.</summary>
    public static InstallKind DetectInstallKind(string executable)
    {
        string folder = Path.GetDirectoryName(executable);

        // Inno Setup deja el desinstalador junto al programa.
        if (File.Exists(Path.Combine(folder, "unins000.exe")))
        {
            return InstallKind.Installer;
        }

        // Las versiones publicadas son un único .exe; con la .dll al lado es una compilación de desarrollo.
        // winget comprueba el hash de sus portables, así que los tiene que actualizar él.
        bool replaceable = !File.Exists(Path.Combine(folder, "MediaGrab.dll"))
            && !executable.Contains(@"\WinGet\", StringComparison.OrdinalIgnoreCase)
            && CanWriteTo(folder);

        return replaceable ? InstallKind.Portable : InstallKind.Unsupported;
    }

    /// <summary>Archivo de la release que corresponde a esta instalación, o null si hay que actualizar a mano.</summary>
    public static ReleaseAsset SelectAsset(AppRelease release, InstallKind kind, Architecture architecture)
    {
        if (kind == InstallKind.Unsupported)
        {
            return null;
        }

        string suffix = $"-win-{architecture.ToString().ToLowerInvariant()}-{(kind == InstallKind.Installer ? "setup" : "portable")}.exe";

        // Sin hash no se puede comprobar la descarga, y no se ejecuta nada sin comprobar.
        return release.Assets.FirstOrDefault(asset =>
            asset.Name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
            && asset.Url.StartsWith(DownloadUrlPrefix, StringComparison.OrdinalIgnoreCase)
            && asset.Sha256 != null);
    }

    /// <summary>Descarga el archivo, comprueba su hash y devuelve su ruta.</summary>
    /// <exception cref="HttpRequestException">No se pudo descargar.</exception>
    /// <exception cref="InvalidDataException">El contenido no es el publicado.</exception>
    public static async Task<string> DownloadAsync(ReleaseAsset asset, IProgress<int> progress, CancellationToken cancellationToken)
    {
        // El nombre lo pone la app, no la respuesta: así no puede salirse de la carpeta.
        string folder = Path.Combine(UpdatesFolder, Guid.NewGuid().ToString("N"));
        string path = Path.Combine(folder, "MediaGrab-update.exe");
        Directory.CreateDirectory(folder);

        try
        {
            using HttpClient client = new() { Timeout = Timeout.InfiniteTimeSpan };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MediaGrab");

            await DownloadAsync(client, asset, path, progress, cancellationToken).ConfigureAwait(false);
            return path;
        }
        catch
        {
            TryDeleteFolder(folder);
            throw;
        }
    }

    internal static async Task DownloadAsync(
        HttpClient client, ReleaseAsset asset, string path, IProgress<int> progress, CancellationToken cancellationToken)
    {
        using CancellationTokenSource stall = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stall.CancelAfter(StallTimeout);

        try
        {
            using HttpResponseMessage response = await client
                .GetAsync(asset.Url, HttpCompletionOption.ResponseHeadersRead, stall.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            long total = response.Content.Headers.ContentLength ?? 0;
            long received = 0;
            int lastPercent = -1;
            byte[] buffer = new byte[81920];

            using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            using Stream source = await response.Content.ReadAsStreamAsync(stall.Token).ConfigureAwait(false);
            using FileStream target = new(path, FileMode.Create, FileAccess.Write, FileShare.None);

            int read;
            while ((read = await source.ReadAsync(buffer, stall.Token).ConfigureAwait(false)) > 0)
            {
                stall.CancelAfter(StallTimeout);
                hash.AppendData(buffer, 0, read);
                await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);

                received += read;
                int percent = total > 0 ? (int)Math.Min(100, received * 100 / total) : -1;
                if (percent != lastPercent)
                {
                    lastPercent = percent;
                    progress?.Report(percent);
                }
            }

            if (!Convert.ToHexString(hash.GetHashAndReset()).Equals(asset.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("El archivo descargado no coincide con el publicado en GitHub. Vuelve a intentarlo.");
            }
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new HttpRequestException("La descarga se ha detenido: GitHub no responde.", ex);
        }
    }

    /// <summary>Inicia la sustitución. Después hay que cerrar la app; la versión nueva se abre sola.</summary>
    public static void Launch(string downloadedFile, InstallKind kind, string executable)
    {
        // /RELAUNCH es propio de MediaGrab.iss. Si el usuario eligió otra carpeta, el instalador la recuerda.
        string[] arguments = kind == InstallKind.Installer
            ? ["/SP-", "/SILENT", "/NORESTART", "/CLOSEAPPLICATIONS", "/RELAUNCH=1"]
            : [ApplyArgument, executable, Environment.ProcessId.ToString(CultureInfo.InvariantCulture)];

        Start(downloadedFile, arguments, Path.GetDirectoryName(executable));
    }

    /// <summary>
    /// Si la app se ha abierto para completar una actualización, sustituye el portable antiguo y lo abre.
    /// Devuelve false si es un inicio normal.
    /// </summary>
    /// <param name="confirmRetry">Pregunta si se vuelve a intentar tras un error.</param>
    public static bool TryApply(string[] args, Func<string, bool> confirmRetry)
    {
        if (args.Length != 3 || args[0] != ApplyArgument
            || !int.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out int processId))
        {
            return false;
        }

        string target = args[1];
        WaitForExit(processId);

        while (true)
        {
            try
            {
                Replace(Environment.ProcessPath, target);
                break;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (!confirmRetry(ex.Message))
                {
                    break;
                }
            }
        }

        // Si no se ha podido sustituir, se vuelve a abrir la versión que había.
        if (File.Exists(target))
        {
            Start(target, [], Path.GetDirectoryName(target));
        }

        return true;
    }

    /// <summary>Borra las descargas de actualizaciones anteriores.</summary>
    public static void CleanUp()
    {
        try
        {
            // Las recientes pueden estar en uso por otra ventana o por la actualización que acaba de terminar.
            IEnumerable<DirectoryInfo> old = new DirectoryInfo(UpdatesFolder).EnumerateDirectories()
                .Where(folder => folder.CreationTimeUtc < DateTime.UtcNow.AddHours(-1));

            foreach (DirectoryInfo folder in old)
            {
                TryDeleteFolder(folder.FullName);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Normalmente, porque aún no se ha actualizado nunca.
        }
    }

    /// <summary>Copia junto al destino y cambia el nombre al final: un fallo a medias no estropea el .exe actual.</summary>
    internal static void Replace(string source, string target)
    {
        string temporary = target + ".new";

        try
        {
            File.Copy(source, temporary, overwrite: true);
            File.Move(temporary, target, overwrite: true);
        }
        catch
        {
            TryDeleteFile(temporary);
            throw;
        }
    }

    private static void WaitForExit(int processId)
    {
        try
        {
            using Process process = Process.GetProcessById(processId);
            process.WaitForExit(TimeSpan.FromSeconds(30));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Ya se ha cerrado.
        }
    }

    private static void Start(string fileName, IEnumerable<string> arguments, string workingDirectory)
    {
        ProcessStartInfo startInfo = new(fileName) { UseShellExecute = false, WorkingDirectory = workingDirectory };
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(startInfo);
    }

    private static bool CanWriteTo(string folder)
    {
        try
        {
            string probe = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
            using FileStream stream = new(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static void TryDeleteFolder(string path)
    {
        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Se volverá a intentar en otro inicio.
        }
    }
}
