using System;
using System.Linq;
using MediaGrab.Models;
using MediaGrab.Services;
using Xunit;

namespace MediaGrab.Tests;

public class MediaInfoReaderTests
{
    [Fact]
    public void Video_LeeCalidadesYMiniatura()
    {
        MediaInfo info = MediaInfoReader.Parse("""
            {"_type":"video","title":"Prueba","uploader":"Autor","duration":65.4,
             "formats":[{"vcodec":"none","height":90},{"vcodec":"none","height":720},{"vcodec":"avc1","height":360},
                        {"vcodec":"vp9","height":1080},{"vcodec":"av01","height":1080},{"vcodec":"avc1","height":null}],
             "thumbnails":[{"url":"https://i/x.webp","width":320},{"url":"https://i/max.jpg","width":1920},{"url":"https://i/ok.jpg?s=1","width":336}]}
            """);

        Assert.Equal("Prueba", info.Title);
        Assert.Equal([1080, 360], info.Heights);
        Assert.Equal(TimeSpan.FromSeconds(65.4), info.Duration);
        Assert.Equal("https://i/ok.jpg?s=1", info.ThumbnailUrl);
        Assert.False(info.IsPlaylist);
    }

    [Fact]
    public void DatosMinimos_NoFalla()
    {
        MediaInfo info = MediaInfoReader.Parse("""{"id":"abc","duration":null}""");

        Assert.Equal("abc", info.Title);
        Assert.Empty(info.Heights);
        Assert.Null(info.Duration);
        Assert.Null(info.ThumbnailUrl);
    }

    [Fact]
    public void Lista_DevuelveSusVideosSinRepetir()
    {
        MediaInfo info = MediaInfoReader.Parse("""
            {"_type":"playlist","title":"Lista","entries":[
              {"_type":"url","url":"https://e/1","title":"Uno"},
              {"_type":"url","url":"https://e/2","title":null},
              {"_type":"url","url":"https://e/1","title":"Uno"}]}
            """);

        Assert.True(info.IsPlaylist);
        Assert.Equal(["https://e/1", "https://e/2"], info.Entries.Select(entry => entry.Url));
        Assert.Equal("https://e/2", info.Entries[1].Title);
    }

    [Fact]
    public void Lista_ConVideosSinEnlacePropioSeDescargaEntera()
    {
        MediaInfo info = MediaInfoReader.Parse("""
            {"_type":"playlist","title":"Página","entries":[{"_type":"video","url":"https://cdn/v.mp4?token=1","title":"Uno"}]}
            """);

        Assert.True(info.IsPlaylist);
        Assert.Equal(1, info.EntryCount);
        Assert.Empty(info.Entries);
    }

    [Fact]
    public void Calidad_EligeLaMasParecidaSinSuperarla()
    {
        var options = QualityOption.For(DownloadFormat.Mp4, [2160, 720, 480]);

        Assert.Equal("La mejor (2160p)", options[0].Text);
        Assert.Equal(720, options[QualityOption.IndexOfClosest(options, 1080)].Value);
        Assert.Equal(480, options[QualityOption.IndexOfClosest(options, 360)].Value);
        Assert.Equal(0, options[QualityOption.IndexOfClosest(options, 0)].Value);
    }
}
