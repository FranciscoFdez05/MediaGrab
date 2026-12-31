using System;
using System.IO;
using System.Linq;
using MediaGrab.Infrastructure;
using MediaGrab.Models;
using MediaGrab.Services;
using Xunit;

namespace MediaGrab.Tests;

public class InputTests
{
    [Fact]
    public void Enlaces_SeExtraenSinRepetirYSinTexto()
    {
        Assert.Equal(
            ["https://a.com/1", "http://b.com/2"],
            WebLinks.Extract("https://a.com/1\r\nMi título\r\n http://b.com/2 ftp://c.com https://a.com/1"));
        Assert.Empty(WebLinks.Extract(null));
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=abc&list=PL123", true)]
    [InlineData("https://youtu.be/abc?list=PL123", true)]
    [InlineData("https://www.youtube.com/watch?v=abc", false)]
    [InlineData("https://www.youtube.com/watch?v=abc&list=RDabc", false)]
    [InlineData("https://www.youtube.com/playlist?list=PL123", false)]
    [InlineData("https://notyoutube.com/watch?v=abc&list=PL123", false)]
    [InlineData("ytsearch:algo", false)]
    public void Enlaces_VideoDentroDeUnaLista(string url, bool expected)
    {
        Assert.Equal(expected, WebLinks.IsVideoInPlaylist(url));
    }

    [Fact]
    public void Enlaces_PaginaDeLista()
    {
        Assert.True(WebLinks.IsPlaylistPage("https://music.youtube.com/playlist?list=PL123"));
        Assert.False(WebLinks.IsPlaylistPage("https://www.youtube.com/watch?v=abc&list=PL123"));
    }

    [Theory]
    [InlineData("90", 90)]
    [InlineData("1:30", 90)]
    [InlineData("75:00", 4500)]
    [InlineData(" 1:02:03 ", 3723)]
    public void Tiempo_Valido(string text, int seconds)
    {
        Assert.True(TimeSection.TryParseTime(text, out TimeSpan time));
        Assert.Equal(seconds, time.TotalSeconds);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1:60")]
    [InlineData("1::2")]
    [InlineData("-5")]
    [InlineData("1:2:3:4")]
    [InlineData("abc")]
    [InlineData("99999999999")]
    public void Tiempo_NoValido(string text)
    {
        Assert.False(TimeSection.TryParseTime(text, out _));
    }

    [Fact]
    public void Fragmento()
    {
        Assert.True(TimeSection.TryCreate("", " ", out TimeSection none, out _));
        Assert.Null(none);

        Assert.True(TimeSection.TryCreate("1:30", "", out TimeSection open, out _));
        Assert.Equal("*90-inf", open.ToYtDlpRange());
        Assert.Equal("1m30s-fin", open.ToFileNameText());

        Assert.True(TimeSection.TryCreate("", "1:00:05", out TimeSection fromStart, out _));
        Assert.Equal("*0-3605", fromStart.ToYtDlpRange());
        Assert.Equal("0m00s-1h00m05s", fromStart.ToFileNameText());

        Assert.False(TimeSection.TryCreate("20", "10", out _, out string error));
        Assert.Contains("posterior", error);
    }

    [Theory]
    [InlineData("v1.4.0", true)]
    [InlineData("1.4", true)]
    [InlineData("1.3.0", false)]
    [InlineData("v1.3", false)]
    [InlineData("1.2.0", false)]
    [InlineData("nightly", false)]
    public void Actualizaciones_ComparaVersiones(string tag, bool isNewer)
    {
        // La versión del ensamblado siempre tiene cuatro partes.
        AppRelease newer = UpdateChecker.SelectNewer($$"""{"tag_name":"{{tag}}"}""", new Version(1, 3, 0, 0));

        Assert.Equal(isNewer, newer != null);
    }

    [Fact]
    public void Actualizaciones_RespuestaInesperada()
    {
        Assert.Null(UpdateChecker.SelectNewer("<html>", new Version(1, 0)));
        Assert.Null(UpdateChecker.SelectNewer("[]", new Version(1, 0)));
        Assert.Null(UpdateChecker.SelectNewer("""{"tag_name":5}""", new Version(1, 0)));
    }

    [Fact]
    public void Historial_SeGuardaLimitaYToleraArchivosDanados()
    {
        string folder = Directory.CreateTempSubdirectory("mediagrab-tests").FullName;
        string path = Path.Combine(folder, "datos", "history.json");

        try
        {
            DownloadHistory history = new(path);
            for (int i = 0; i <= DownloadHistory.MaxEntries; i++)
            {
                history.Add(new HistoryEntry { Title = "Vídeo " + i, Format = DownloadFormat.Mp3 });
            }

            DownloadHistory reloaded = new(path);
            Assert.Equal(DownloadHistory.MaxEntries, reloaded.Entries.Count);
            Assert.Equal("Vídeo " + DownloadHistory.MaxEntries, reloaded.Entries[0].Title);
            Assert.Equal(DownloadFormat.Mp3, reloaded.Entries[0].Format);

            reloaded.Clear();
            Assert.Empty(new DownloadHistory(path).Entries);

            File.WriteAllText(path, "{dañado");
            Assert.Empty(new DownloadHistory(path).Entries);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
