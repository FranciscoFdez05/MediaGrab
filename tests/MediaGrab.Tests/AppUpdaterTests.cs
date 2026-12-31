using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using MediaGrab.Models;
using MediaGrab.Services;
using Xunit;

namespace MediaGrab.Tests;

public sealed class AppUpdaterTests : IDisposable
{
    private const string BaseUrl = "https://github.com/FranciscoFdez05/MediaGrab/releases/download/v1.4.0/";

    private readonly string folder = Directory.CreateTempSubdirectory("mediagrab-tests").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void Release_EligeElArchivoDeEstaInstalacion()
    {
        string hash = new('a', 64);
        AppRelease release = UpdateChecker.SelectNewer($$"""
            {"tag_name":"v1.4.0","assets":[
              {"name":"MediaGrab-1.4.0-win-x64-setup.exe","browser_download_url":"{{BaseUrl}}a","digest":"sha256:{{hash}}"},
              {"name":"MediaGrab-1.4.0-win-x64-portable.exe","browser_download_url":"{{BaseUrl}}b","digest":"sha256:{{hash}}"},
              {"name":"MediaGrab-1.4.0-win-x86-setup.exe","browser_download_url":"{{BaseUrl}}c","digest":null},
              {"name":"MediaGrab-1.4.0-win-arm64-setup.exe","browser_download_url":"https://example.com/d","digest":"sha256:{{hash}}"},
              {"name":"SHA256SUMS"}]}
            """, new Version(1, 3, 0, 0));

        Assert.Equal(BaseUrl + "a", AppUpdater.SelectAsset(release, InstallKind.Installer, Architecture.X64).Url);
        Assert.Equal(BaseUrl + "b", AppUpdater.SelectAsset(release, InstallKind.Portable, Architecture.X64).Url);
        Assert.Null(AppUpdater.SelectAsset(release, InstallKind.Unsupported, Architecture.X64));

        // Sin hash, de otro sitio o sin archivo para la arquitectura: hay que actualizar a mano.
        Assert.Null(AppUpdater.SelectAsset(release, InstallKind.Installer, Architecture.X86));
        Assert.Null(AppUpdater.SelectAsset(release, InstallKind.Installer, Architecture.Arm64));
        Assert.Null(AppUpdater.SelectAsset(release, InstallKind.Portable, Architecture.X86));
    }

    [Fact]
    public void Instalacion_SeReconocePorLosArchivosVecinos()
    {
        string executable = Path.Combine(folder, "MediaGrab.exe");
        Assert.Equal(InstallKind.Portable, AppUpdater.DetectInstallKind(executable));
        Assert.Empty(Directory.GetFiles(folder));

        File.WriteAllText(Path.Combine(folder, "MediaGrab.dll"), "");
        Assert.Equal(InstallKind.Unsupported, AppUpdater.DetectInstallKind(executable));

        File.WriteAllText(Path.Combine(folder, "unins000.exe"), "");
        Assert.Equal(InstallKind.Installer, AppUpdater.DetectInstallKind(executable));

        string winget = Directory.CreateDirectory(Path.Combine(folder, "WinGet", "Packages")).FullName;
        Assert.Equal(InstallKind.Unsupported, AppUpdater.DetectInstallKind(Path.Combine(winget, "MediaGrab.exe")));
    }

    [Fact]
    public async Task Descarga_CompruebaElHash()
    {
        byte[] content = RandomNumberGenerator.GetBytes(200_000);
        string path = Path.Combine(folder, "descarga.exe");
        using HttpClient client = new(new FixedResponse(content));

        ReleaseAsset valid = new("a", BaseUrl + "a", Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant());
        await AppUpdater.DownloadAsync(client, valid, path, null, CancellationToken.None);
        Assert.Equal(content, File.ReadAllBytes(path));

        ReleaseAsset tampered = valid with { Sha256 = new string('0', 64) };
        await Assert.ThrowsAsync<InvalidDataException>(
            () => AppUpdater.DownloadAsync(client, tampered, path, null, CancellationToken.None));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => AppUpdater.DownloadAsync(client, valid, path, null, new CancellationToken(canceled: true)));
    }

    [Fact]
    public void Sustitucion_NoEstropeaElEjecutableSiFalla()
    {
        string source = Path.Combine(folder, "nuevo.exe");
        string target = Path.Combine(folder, "MediaGrab.exe");
        File.WriteAllText(source, "nuevo");
        File.WriteAllText(target, "antiguo");

        using (new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Exception error = Record.Exception(() => AppUpdater.Replace(source, target));
            Assert.True(error is IOException or UnauthorizedAccessException);
        }

        Assert.Equal("antiguo", File.ReadAllText(target));
        Assert.False(File.Exists(target + ".new"));

        AppUpdater.Replace(source, target);
        Assert.Equal("nuevo", File.ReadAllText(target));
        Assert.False(File.Exists(target + ".new"));
    }

    [Fact]
    public void Inicio_NormalNoAplicaNada()
    {
        Assert.False(AppUpdater.TryApply([], _ => false));
        Assert.False(AppUpdater.TryApply(["--apply-update"], _ => false));
        Assert.False(AppUpdater.TryApply(["--apply-update", "a.exe", "no-es-un-numero"], _ => false));
    }

    private sealed class FixedResponse(byte[] content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(content) });
        }
    }
}
