using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediaGrab.Models;
using MediaGrab.Services;
using Xunit;

namespace MediaGrab.Tests;

public class DownloadQueueTests
{
    private static DownloadRequest Request(string id) => new("https://example.com/" + id, "C:\\Descargas", DownloadFormat.Mp4, 0);

    private static Task<DownloadResult> Succeed(DownloadRequest request) => Task.FromResult(DownloadResult.Completed(request.Url + ".mp4"));

    [Fact]
    public async Task DescargaEnOrdenYUnFalloNoDetieneALosSiguientes()
    {
        List<string> order = [];
        DownloadQueue queue = new((request, _, _) =>
        {
            order.Add(request.Url[^1..]);
            return request.Url.EndsWith('b') ? Task.FromResult(DownloadResult.Failed("roto"))
                : request.Url.EndsWith('c') ? throw new InvalidOperationException("excepción")
                : Succeed(request);
        });

        foreach (string id in new[] { "a", "b", "c", "d" })
        {
            queue.Add(Request(id));
        }

        await queue.RunAsync();

        Assert.Equal(["a", "b", "c", "d"], order);
        Assert.Equal(
            [QueueItemState.Completed, QueueItemState.Failed, QueueItemState.Failed, QueueItemState.Completed],
            queue.Items.Select(item => item.State));
        Assert.Equal("roto", queue.Items[1].ErrorDetails);
        Assert.Equal("excepción", queue.Items[2].ErrorDetails);
        Assert.False(queue.IsRunning);
    }

    [Fact]
    public async Task CancelarElActual_ContinuaConElSiguiente()
    {
        DownloadQueue queue = new(async (request, _, token) =>
        {
            if (request.Url.EndsWith('a'))
            {
                await Task.Delay(Timeout.Infinite, token);
            }

            return await Succeed(request);
        });
        QueueItem first = queue.Add(Request("a"));
        QueueItem second = queue.Add(Request("b"));

        Task run = queue.RunAsync();
        Assert.Same(first, queue.Current);
        queue.Cancel(first);
        await run.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(QueueItemState.Canceled, first.State);
        Assert.Equal(QueueItemState.Completed, second.State);
    }

    [Fact]
    public async Task CancelarTodo_NoArrancaLosPendientes()
    {
        int started = 0;
        DownloadQueue queue = new(async (request, _, token) =>
        {
            started++;
            await Task.Delay(Timeout.Infinite, token);
            return await Succeed(request);
        });
        queue.Add(Request("a"));
        queue.Add(Request("b"));

        Task run = queue.RunAsync();
        queue.CancelAll();
        await run.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(1, started);
        Assert.All(queue.Items, item => Assert.Equal(QueueItemState.Canceled, item.State));
    }

    [Fact]
    public async Task Reintentar_VuelveADescargarSoloLoFallido()
    {
        int attempts = 0;
        DownloadQueue queue = new((request, _, _) =>
            ++attempts == 1 ? Task.FromResult(DownloadResult.Failed("roto")) : Succeed(request));
        QueueItem item = queue.Add(Request("a"));

        await queue.RunAsync();
        queue.Retry(item);
        await queue.RunAsync();
        queue.Retry(item);

        Assert.Equal(2, attempts);
        Assert.Equal(QueueItemState.Completed, item.State);
        Assert.Null(item.ErrorDetails);
    }

    [Fact]
    public async Task AnadirDuranteLaDescarga_SeDescargaEnLaMismaTanda()
    {
        DownloadQueue queue = null;
        queue = new DownloadQueue((request, _, _) =>
        {
            if (request.Url.EndsWith('a'))
            {
                queue.Add(Request("b"));
            }

            return Succeed(request);
        });
        int finished = 0;
        queue.Finished += () => finished++;
        queue.Add(Request("a"));

        await queue.RunAsync();
        await queue.RunAsync();

        Assert.All(queue.Items, item => Assert.Equal(QueueItemState.Completed, item.State));
        Assert.Equal(2, queue.Items.Count);
        Assert.Equal(1, finished);
    }

    [Fact]
    public async Task NoSePuedeQuitarLoQueSeEstaDescargando()
    {
        TaskCompletionSource<DownloadResult> pending = new();
        DownloadQueue queue = new((_, _, _) => pending.Task);
        QueueItem item = queue.Add(Request("a"));

        Task run = queue.RunAsync();
        Assert.False(queue.Remove(item));

        pending.SetResult(DownloadResult.Completed(null));
        await run;

        Assert.Equal("C:\\Descargas", item.FilePath);
        Assert.True(queue.Remove(item));
        Assert.Empty(queue.Items);
    }
}
