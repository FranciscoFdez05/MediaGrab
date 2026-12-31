using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MediaGrab.Models;
using MediaGrab.Services;

namespace MediaGrab.UI;

/// <summary>
/// Historial de descargas terminadas.
/// </summary>
[DesignerCategory("Code")]
internal sealed class HistoryForm : Form
{
    private readonly DownloadHistory history;
    private readonly Action<string> showInFolder;
    private readonly ThemedListView list = new()
    {
        Dock = DockStyle.Fill,
        EmptyText = "Todavía no hay descargas en el historial",
        AccessibleName = "Historial de descargas"
    };

    private readonly ThemedButton showButton = CreateButton("Mostrar en la carpeta");
    private readonly ThemedButton repeatButton = CreateButton("Descargar otra vez");
    private readonly ThemedButton copyButton = CreateButton("Copiar enlace");
    private readonly ThemedButton removeButton = CreateButton("Quitar");
    private readonly ThemedButton clearButton = CreateButton("Borrar historial");

    public HistoryForm(DownloadHistory history, Action<string> showInFolder)
    {
        this.history = history;
        this.showInFolder = showInFolder;

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9F);
        Text = "Historial de descargas";
        ClientSize = new Size(680, 400);
        MinimumSize = new Size(600, 260);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ShowIcon = false;
        MinimizeBox = false;
        KeyPreview = true;

        list.Columns.Add("Fecha");
        list.Columns.Add("Título");
        list.Columns.Add("Formato");

        FlowLayoutPanel buttons = new()
        {
            AutoSize = true,
            Dock = DockStyle.Bottom,
            Padding = new Padding(9, 7, 9, 9),
            WrapContents = false
        };
        buttons.Controls.AddRange([showButton, repeatButton, copyButton, removeButton, clearButton]);

        Panel body = new() { Dock = DockStyle.Fill, Padding = new Padding(12, 12, 12, 0) };
        FieldFrame frame = new() { Dock = DockStyle.Fill, Padding = new Padding(4) };
        frame.Controls.Add(list);
        body.Controls.Add(frame);
        Controls.Add(body);
        Controls.Add(buttons);

        Theme.Apply(this);

        foreach (HistoryEntry entry in history.Entries)
        {
            list.Items.Add(new ListViewItem([entry.Date.ToString("g"), entry.Title, entry.Format == DownloadFormat.Mp3 ? "MP3" : "MP4"])
            {
                Tag = entry,
                ToolTipText = entry.FilePath
            });
        }

        list.SelectedIndexChanged += (_, _) => UpdateActions();
        list.ClientSizeChanged += (_, _) => ResizeColumns();
        list.DoubleClick += (_, _) => ShowSelected();
        showButton.Click += (_, _) => ShowSelected();
        repeatButton.Click += (_, _) => Repeat();
        copyButton.Click += (_, _) => CopyUrl();
        removeButton.Click += (_, _) => RemoveSelected();
        clearButton.Click += (_, _) => ClearAll();
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        };

        UpdateActions();
    }

    /// <summary>Descarga que se quiere repetir. Solo tiene valor si el diálogo devuelve OK.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public HistoryEntry EntryToRepeat { get; private set; }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        ResizeColumns();
    }

    private HistoryEntry[] Selected()
    {
        return list.SelectedItems.Cast<ListViewItem>().Select(row => (HistoryEntry)row.Tag).ToArray();
    }

    private void UpdateActions()
    {
        int count = list.SelectedItems.Count;
        showButton.Enabled = repeatButton.Enabled = copyButton.Enabled = count == 1;
        removeButton.Enabled = count > 0;
        clearButton.Enabled = list.Items.Count > 0;
    }

    private void ShowSelected()
    {
        if (Selected() is [HistoryEntry entry])
        {
            showInFolder(entry.FilePath);
        }
    }

    private void Repeat()
    {
        if (Selected() is [HistoryEntry entry])
        {
            EntryToRepeat = entry;
            DialogResult = DialogResult.OK;
        }
    }

    private void CopyUrl()
    {
        if (Selected() is not [HistoryEntry entry] || string.IsNullOrEmpty(entry.Url))
        {
            return;
        }

        try
        {
            Clipboard.SetText(entry.Url);
        }
        catch (ExternalException)
        {
            // Otro programa tiene el portapapeles bloqueado en este momento.
        }
    }

    private void RemoveSelected()
    {
        foreach (ListViewItem row in list.SelectedItems.Cast<ListViewItem>().ToArray())
        {
            history.Remove((HistoryEntry)row.Tag);
            list.Items.Remove(row);
        }

        UpdateActions();
    }

    private void ClearAll()
    {
        if (MessageBox.Show(this, "¿Borrar todo el historial? Los archivos descargados no se tocan.", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        history.Clear();
        list.Items.Clear();
        UpdateActions();
    }

    private void ResizeColumns()
    {
        int date = LogicalToDeviceUnits(125);
        int format = LogicalToDeviceUnits(70);

        list.Columns[0].Width = date;
        list.Columns[2].Width = format;
        list.Columns[1].Width = Math.Max(LogicalToDeviceUnits(120), list.ClientSize.Width - date - format);
    }

    private static ThemedButton CreateButton(string text)
    {
        return new ThemedButton { AutoSize = true, Text = text, MinimumSize = new Size(80, 30) };
    }
}
