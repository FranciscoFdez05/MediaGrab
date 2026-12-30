using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MediaGrab.Models;
using MediaGrab.Services;

namespace MediaGrab.UI;

/// <summary>
/// Lista de descargas de la cola, con sus acciones.
/// </summary>
[DesignerCategory("Code")]
internal sealed class QueuePanel : TableLayoutPanel
{
    private const int FormatColumnWidth = 125;
    private const int StatusColumnWidth = 230;

    /// <summary>ListView que no parpadea al actualizar el progreso varias veces por segundo.</summary>
    private sealed class SmoothListView : ListView
    {
        public SmoothListView()
        {
            DoubleBuffered = true;
        }
    }

    private readonly SmoothListView list = new()
    {
        View = View.Details,
        FullRowSelect = true,
        HeaderStyle = ColumnHeaderStyle.Nonclickable,
        ShowItemToolTips = true,
        Dock = DockStyle.Fill,
        AccessibleName = "Cola de descargas"
    };

    private readonly Button cancelButton = CreateButton("Cancelar");
    private readonly Button retryButton = CreateButton("Reintentar");
    private readonly Button cancelAllButton = CreateButton("Cancelar todo");
    private readonly Button clearButton = CreateButton("Limpiar terminadas");
    private readonly ToolStripMenuItem showFileItem = new("Mostrar en la carpeta");
    private readonly ToolStripMenuItem detailsItem = new("Ver detalles del error");
    private readonly ToolStripMenuItem cancelItem = new("Cancelar");
    private readonly ToolStripMenuItem retryItem = new("Reintentar");
    private readonly ToolStripMenuItem removeItem = new("Quitar de la lista") { ShortcutKeyDisplayString = "Supr" };
    private readonly ContextMenuStrip menu = new();
    private readonly Dictionary<QueueItem, ListViewItem> rows = [];

    private DownloadQueue queue;

    public QueuePanel()
    {
        ColumnCount = 1;
        RowCount = 2;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        RowStyles.Add(new RowStyle());

        list.Columns.Add("Título");
        list.Columns.Add("Formato");
        list.Columns.Add("Estado");

        FlowLayoutPanel buttons = new()
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            WrapContents = false
        };
        buttons.Controls.AddRange([cancelButton, retryButton, cancelAllButton, clearButton]);

        Controls.Add(list, 0, 0);
        Controls.Add(buttons, 0, 1);

        menu.Items.AddRange([showFileItem, detailsItem, new ToolStripSeparator(), cancelItem, retryItem, removeItem]);
        list.ContextMenuStrip = menu;

        list.SelectedIndexChanged += (_, _) => UpdateActions();
        list.SizeChanged += (_, _) => ResizeColumns();
        list.DoubleClick += (_, _) => OpenSelected();
        list.KeyDown += List_KeyDown;
        menu.Opening += (_, e) => e.Cancel = list.SelectedItems.Count == 0;

        cancelButton.Click += (_, _) => CancelSelected();
        cancelItem.Click += (_, _) => CancelSelected();
        retryButton.Click += (_, _) => RetrySelected();
        retryItem.Click += (_, _) => RetrySelected();
        removeItem.Click += (_, _) => Remove(Selected());
        cancelAllButton.Click += (_, _) => queue.CancelAll();
        clearButton.Click += (_, _) => Remove(queue.Items.Where(item => item.State == QueueItemState.Completed).ToArray());
        showFileItem.Click += (_, _) => OpenSelected();
        detailsItem.Click += (_, _) => OpenSelected();
    }

    /// <summary>Se quiere ver el archivo (si terminó bien) o el error (si falló) de un elemento.</summary>
    public event Action<QueueItem> OpenRequested;

    /// <summary>Hay elementos que han vuelto a la espera y hay que poner en marcha la cola.</summary>
    public event Action RetryRequested;

    public void Bind(DownloadQueue source)
    {
        queue = source;
        queue.ItemChanged += UpdateRow;
        UpdateActions();
    }

    /// <summary>Vuelve a pintar los estados con los colores del tema actual.</summary>
    public void RefreshColors()
    {
        foreach (QueueItem item in rows.Keys.ToArray())
        {
            UpdateRow(item);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ResizeColumns();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            menu.Dispose();
        }

        base.Dispose(disposing);
    }

    private void UpdateRow(QueueItem item)
    {
        if (!rows.TryGetValue(item, out ListViewItem row))
        {
            row = new ListViewItem([string.Empty, DescribeFormat(item.Request), string.Empty]) { Tag = item };
            rows.Add(item, row);
            list.Items.Add(row);
            row.EnsureVisible();
        }

        SetText(row.SubItems[0], item.Title);
        SetText(row.SubItems[2], item.Status);

        Color color = item.State switch
        {
            QueueItemState.Running => Theme.Accent,
            QueueItemState.Completed => Theme.Success,
            QueueItemState.Failed => Theme.Error,
            QueueItemState.Canceled => Theme.Muted,
            _ => SystemColors.WindowText
        };

        if (row.ForeColor != color)
        {
            row.ForeColor = color;
        }

        row.ToolTipText = item.State == QueueItemState.Failed ? $"{item.Title}\nDoble clic para ver el error" : item.Title;
        UpdateActions();
    }

    private static void SetText(ListViewItem.ListViewSubItem cell, string text)
    {
        if (cell.Text != text)
        {
            cell.Text = text;
        }
    }

    private static string DescribeFormat(DownloadRequest request)
    {
        string quality = request.Quality <= 0 ? string.Empty
            : request.Format == DownloadFormat.Mp3 ? $" {request.Quality}k"
            : $" {request.Quality}p";

        return request.FormatName + quality + (request.Section != null ? " (corte)" : string.Empty);
    }

    private QueueItem[] Selected()
    {
        return list.SelectedItems.Cast<ListViewItem>().Select(row => (QueueItem)row.Tag).ToArray();
    }

    private void UpdateActions()
    {
        QueueItem[] selected = Selected();

        cancelButton.Enabled = cancelItem.Enabled = selected.Any(item => item.IsActive && !item.IsCancelling);
        retryButton.Enabled = retryItem.Enabled = selected.Any(item => item.CanRetry);
        removeItem.Enabled = selected.Any(item => item.State != QueueItemState.Running);
        showFileItem.Enabled = selected.Length == 1 && selected[0].State == QueueItemState.Completed;
        detailsItem.Enabled = selected.Length == 1 && selected[0].State == QueueItemState.Failed;
        cancelAllButton.Enabled = queue?.Items.Any(item => item.IsActive && !item.IsCancelling) == true;
        clearButton.Enabled = queue?.Items.Any(item => item.State == QueueItemState.Completed) == true;
    }

    private void List_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.KeyData)
        {
            case Keys.Delete:
                Remove(Selected());
                e.Handled = true;
                break;
            case Keys.Control | Keys.A:
                foreach (ListViewItem row in list.Items)
                {
                    row.Selected = true;
                }
                e.Handled = true;
                break;
        }
    }

    private void OpenSelected()
    {
        QueueItem[] selected = Selected();

        if (selected.Length == 1 && selected[0].State is QueueItemState.Completed or QueueItemState.Failed)
        {
            OpenRequested?.Invoke(selected[0]);
        }
    }

    private void CancelSelected()
    {
        // Los pendientes primero, para que ninguno arranque al cancelar el que está en curso.
        foreach (QueueItem item in Selected().OrderBy(item => item.State == QueueItemState.Running))
        {
            queue.Cancel(item);
        }
    }

    private void RetrySelected()
    {
        foreach (QueueItem item in Selected())
        {
            queue.Retry(item);
        }

        RetryRequested?.Invoke();
    }

    private void Remove(IEnumerable<QueueItem> items)
    {
        list.BeginUpdate();

        foreach (QueueItem item in items)
        {
            if (queue.Remove(item) && rows.Remove(item, out ListViewItem row))
            {
                list.Items.Remove(row);
            }
        }

        list.EndUpdate();
        UpdateActions();
    }

    private void ResizeColumns()
    {
        // Los anchos de columna no se escalan solos con el DPI.
        int format = LogicalToDeviceUnits(FormatColumnWidth);
        int status = LogicalToDeviceUnits(StatusColumnWidth);

        list.Columns[1].Width = format;
        list.Columns[2].Width = status;
        list.Columns[0].Width = Math.Max(LogicalToDeviceUnits(120), list.ClientSize.Width - format - status);
    }

    private static Button CreateButton(string text)
    {
        return new Button
        {
            AutoSize = true,
            Text = text,
            MinimumSize = new Size(80, 27),
            Margin = new Padding(3, 6, 3, 3),
            UseVisualStyleBackColor = true
        };
    }
}
