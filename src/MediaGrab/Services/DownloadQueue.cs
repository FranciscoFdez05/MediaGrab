using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediaGrab.Models;

namespace MediaGrab.Services;

internal enum QueueItemState
{
    Pending,
    Running,
    Completed,
    Failed,
    Canceled
}

/// <summary>
/// Elemento de la cola. Solo lo modifica <see cref="DownloadQueue"/>.
/// </summary>
internal sealed class QueueItem(DownloadRequest request, string title)
{
    public DownloadRequest Request { get; } = request;

    public string Title { get; internal set; } = string.IsNullOrWhiteSpace(title) ? request.Url : title;

    /// <summary>True si aún se muestra el enlace porque no se conoce el título.</summary>
    internal bool HasProvisionalTitle { get; set; } = string.IsNullOrWhiteSpace(title);

    public QueueItemState State { get; internal set; }

    /// <summary>Porcentaje (0-100), o -1 si aún no se conoce.</summary>
    public int Percent { get; internal set; } = -1;

    public string Status { get; internal set; } = "En espera";

    public string FilePath { get; internal set; }

    public string ErrorDetails { get; internal set; }

    internal CancellationTokenSource Cancellation { get; set; }

    public bool IsActive => State is QueueItemState.Pending or QueueItemState.Running;

    public bool IsCancelling => State == QueueItemState.Running && Cancellation?.IsCancellationRequested == true;

    public bool CanRetry => State is QueueItemState.Failed or QueueItemState.Canceled;
}

internal delegate Task<DownloadResult> DownloadOperation(
    DownloadRequest request, IProgress<DownloadProgress> progress, CancellationToken cancellationToken);

/// <summary>
/// Cola que descarga los elementos de uno en uno, en orden. Un fallo no detiene a los siguientes.
/// </summary>
/// <remarks>
/// No es segura para hilos: hay que usarla desde el hilo de la interfaz, donde también se lanzan sus eventos.
/// </remarks>
internal sealed class DownloadQueue(DownloadOperation download)
{
    private readonly List<QueueItem> items = [];

    public event Action<QueueItem> ItemChanged;

    /// <summary>Se lanza cuando ya no quedan elementos por descargar.</summary>
    public event Action Finished;

    public IReadOnlyList<QueueItem> Items => items;

    public bool IsRunning { get; private set; }

    public QueueItem Current => items.FirstOrDefault(item => item.State == QueueItemState.Running);

    public QueueItem Add(DownloadRequest request, string title = null)
    {
        QueueItem item = new(request, title);
        items.Add(item);
        ItemChanged?.Invoke(item);
        return item;
    }

    /// <summary>Descarga todo lo pendiente. Si ya está en marcha no hace nada: lo añadido se descargará a su turno.</summary>
    public async Task RunAsync()
    {
        if (IsRunning || items.All(item => item.State != QueueItemState.Pending))
        {
            return;
        }

        IsRunning = true;

        try
        {
            while (items.FirstOrDefault(item => item.State == QueueItemState.Pending) is { } next)
            {
                await DownloadAsync(next);
            }
        }
        finally
        {
            IsRunning = false;
        }

        Finished?.Invoke();
    }

    public void Cancel(QueueItem item)
    {
        if (item.State == QueueItemState.Pending)
        {
            Update(item, QueueItemState.Canceled, "Cancelada");
        }
        else if (item.State == QueueItemState.Running && !item.IsCancelling)
        {
            item.Status = "Cancelando...";
            item.Cancellation.Cancel();
            ItemChanged?.Invoke(item);
        }
    }

    public void CancelAll()
    {
        // Primero los pendientes: así ninguno arranca al cancelar el que está en curso.
        foreach (QueueItem item in items.OrderByDescending(item => item.State == QueueItemState.Pending).ToArray())
        {
            Cancel(item);
        }
    }

    /// <summary>Vuelve a poner en espera un elemento fallido o cancelado. Después hay que llamar a <see cref="RunAsync"/>.</summary>
    public void Retry(QueueItem item)
    {
        if (!item.CanRetry)
        {
            return;
        }

        item.Percent = -1;
        item.ErrorDetails = null;
        Update(item, QueueItemState.Pending, "En espera");
    }

    /// <summary>Quita un elemento que no se esté descargando. Devuelve false si no se pudo.</summary>
    public bool Remove(QueueItem item)
    {
        return item.State != QueueItemState.Running && items.Remove(item);
    }

    private async Task DownloadAsync(QueueItem item)
    {
        using CancellationTokenSource cancellation = new();
        item.Cancellation = cancellation;
        Update(item, QueueItemState.Running, "Preparando...");

        try
        {
            Progress<DownloadProgress> progress = new(value => OnProgress(item, cancellation, value));
            DownloadResult result = await download(item.Request, progress, cancellation.Token);

            if (result.Success)
            {
                item.Percent = 100;
                item.FilePath = result.FilePath ?? item.Request.DestinationFolder;
                Update(item, QueueItemState.Completed, "Completada");
            }
            else
            {
                item.ErrorDetails = result.Message;
                Update(item, QueueItemState.Failed, "Error");
            }
        }
        catch (OperationCanceledException)
        {
            Update(item, QueueItemState.Canceled, "Cancelada");
        }
        catch (Exception ex)
        {
            // P.ej. la carpeta de destino no se puede crear: es un fallo de este elemento, no de la cola.
            item.ErrorDetails = ex.Message;
            Update(item, QueueItemState.Failed, "Error");
        }
        finally
        {
            item.Cancellation = null;
        }
    }

    private void OnProgress(QueueItem item, CancellationTokenSource source, DownloadProgress progress)
    {
        // Progress<T> avisa de forma asíncrona: se ignora lo que llegue tarde o de un intento anterior.
        if (item.Cancellation != source || item.State != QueueItemState.Running || item.IsCancelling)
        {
            return;
        }

        item.Percent = progress.Percent;
        item.Status = progress.Status;

        if (item.HasProvisionalTitle && !string.IsNullOrEmpty(progress.Title))
        {
            item.Title = progress.Title;
        }

        ItemChanged?.Invoke(item);
    }

    private void Update(QueueItem item, QueueItemState state, string status)
    {
        item.State = state;
        item.Status = status;
        ItemChanged?.Invoke(item);
    }
}
