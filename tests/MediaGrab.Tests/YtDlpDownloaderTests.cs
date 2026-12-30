using System;
using System.IO;
using System.Linq;
using MediaGrab.Infrastructure;
using MediaGrab.Models;
using MediaGrab.Services;
using Xunit;

namespace MediaGrab.Tests;

public class YtDlpDownloaderTests
{
    private static readonly DownloadRequest Mp4 = new("https://example.com/v", "C:\\Descargas", DownloadFormat.Mp4, 0);
    private static readonly DownloadRequest Mp3 = new("https://example.com/v", "C:\\Descargas", DownloadFormat.Mp3, 0);

    private static string[] Arguments(DownloadRequest request) => YtDlpDownloader.BuildArguments(request, "C:\\ruta.txt");

    private static string ValueOf(string[] arguments, string option) => arguments[Array.IndexOf(arguments, option) + 1];

    [Fact]
    public void PorDefectoNoDescargaListasEnteras()
    {
        Assert.Contains("--no-playlist", Arguments(Mp4));
        Assert.DoesNotContain("--yes-playlist", Arguments(Mp4));
    }

    [Fact]
    public void ListaCompleta_SoloSiSePide()
    {
        string[] arguments = Arguments(Mp4 with { WholePlaylist = true });

        Assert.Contains("--yes-playlist", arguments);
        Assert.DoesNotContain("--no-playlist", arguments);
    }

    [Fact]
    public void LaUrlVaAlFinalTrasElSeparador()
    {
        string[] arguments = Arguments(Mp4 with { Url = "--exec=calc" });

        Assert.Equal(["--", "--exec=calc"], arguments.TakeLast(2));
    }

    [Fact]
    public void Mp4_LimitaLaResolucion()
    {
        Assert.Equal("bestvideo+bestaudio/best", ValueOf(Arguments(Mp4), "--format"));
        Assert.Equal(
            "bestvideo[height<=720]+bestaudio/best[height<=720]/best",
            ValueOf(Arguments(Mp4 with { Quality = 720 }), "--format"));
    }

    [Fact]
    public void Compatible_PrefiereH264SoloEnVideo()
    {
        Assert.StartsWith("vcodec:h264", ValueOf(Arguments(Mp4 with { PreferCompatible = true }), "--format-sort"));
        Assert.DoesNotContain("--format-sort", Arguments(Mp4));
        Assert.DoesNotContain("--format-sort", Arguments(Mp3 with { PreferCompatible = true }));
    }

    [Theory]
    [InlineData(0, "0")]
    [InlineData(192, "192K")]
    public void Mp3_Calidad(int quality, string expected)
    {
        Assert.Equal(expected, ValueOf(Arguments(Mp3 with { Quality = quality }), "--audio-quality"));
    }

    [Fact]
    public void Metadatos_LaCaratulaSoloEnMp3()
    {
        Assert.Contains("--embed-thumbnail", Arguments(Mp3 with { EmbedMetadata = true }));
        Assert.Contains("--embed-metadata", Arguments(Mp4 with { EmbedMetadata = true }));
        Assert.DoesNotContain("--embed-thumbnail", Arguments(Mp4 with { EmbedMetadata = true }));
        Assert.DoesNotContain("--embed-metadata", Arguments(Mp3));
    }

    [Fact]
    public void Subtitulos_SoloEnVideoCompleto()
    {
        DownloadRequest request = Mp4 with { SubtitleLanguages = "es,en" };
        TimeSection section = new(TimeSpan.FromSeconds(5), null);

        Assert.Equal("es,en", ValueOf(Arguments(request), "--sub-langs"));
        Assert.DoesNotContain("--sub-langs", Arguments(request with { Section = section }));
        Assert.DoesNotContain("--sub-langs", Arguments(Mp3 with { SubtitleLanguages = "es" }));
    }

    [Fact]
    public void FragmentoYCookies()
    {
        string[] arguments = Arguments(Mp4 with
        {
            Section = new TimeSection(TimeSpan.FromSeconds(90), TimeSpan.FromSeconds(120)),
            CookiesBrowser = "firefox"
        });

        Assert.Equal("*90-120", ValueOf(arguments, "--download-sections"));
        Assert.Contains("--force-keyframes-at-cuts", arguments);
        Assert.Equal("firefox", ValueOf(arguments, "--cookies-from-browser"));
    }

    [Fact]
    public void Nombre_DistingueLasVersionesDelMismoVideo()
    {
        TimeSection section = new(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(70));
        string[] names = new[]
        {
            Mp4, Mp4 with { PreferCompatible = true }, Mp4 with { Section = section },
            Mp3, Mp3 with { Quality = 128 }, Mp3 with { Quality = 320 }
        }.Select(YtDlpDownloader.BuildOutputTemplate).ToArray();

        Assert.Equal(names.Length, names.Distinct().Count());
        Assert.All(names, name => Assert.Contains("[%(id)s]", name));
        Assert.All(names, name => Assert.Equal(-1, Path.GetFileName(name.Replace("%(height& {}p|)s", "")).IndexOfAny(Path.GetInvalidFileNameChars())));
    }

    [Fact]
    public void Nombre_EscapaElPorcentajeDeLaCarpeta()
    {
        Assert.StartsWith("C:\\100%% música\\%(title)", YtDlpDownloader.BuildOutputTemplate(Mp4 with { DestinationFolder = "C:\\100% música" }));
    }

    [Fact]
    public void Errores_SoloMuestraLasLineasDeError()
    {
        string summary = YtDlpDownloader.SummarizeErrors(new ProcessResult(1, "[youtube] abc\r\nWARNING: algo\r\nERROR: Video unavailable"));

        Assert.Equal("ERROR: Video unavailable", summary);
    }

    [Fact]
    public void Errores_SinLineasDeErrorMuestraElFinalDeLaSalida()
    {
        string output = string.Join("\n", Enumerable.Range(1, 40).Select(i => "línea " + i));
        string[] summary = YtDlpDownloader.SummarizeErrors(new ProcessResult(1, output)).Split(Environment.NewLine);

        Assert.Equal(15, summary.Length);
        Assert.Equal("línea 40", summary[^1]);
    }

    [Theory]
    [InlineData("", "código de salida 7")]
    [InlineData("WARNING: Your yt-dlp version is older than 90 days!", "Actualizar yt-dlp")]
    [InlineData("ERROR: Sign in to confirm your age", "pide iniciar sesión")]
    [InlineData("ERROR: Could not copy Chrome cookie database", "Firefox")]
    public void Errores_ExplicaLasCausasConocidas(string output, string expected)
    {
        Assert.Contains(expected, YtDlpDownloader.SummarizeErrors(new ProcessResult(7, output)));
    }
}
