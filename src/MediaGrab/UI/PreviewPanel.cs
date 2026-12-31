using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using MediaGrab.Models;

namespace MediaGrab.UI;

/// <summary>
/// Vista previa del enlace: miniatura, título, autor y duración.
/// </summary>
[DesignerCategory("Code")]
internal sealed class PreviewPanel : TableLayoutPanel
{
    private const string Hint = "Consulta el título, la duración y las calidades antes de descargar.";

    private readonly PictureBox picture = new()
    {
        Size = new Size(112, 63),
        SizeMode = PictureBoxSizeMode.Zoom,
        Margin = new Padding(3, 0, 9, 0)
    };

    private readonly ThemedLabel title = new()
    {
        AutoEllipsis = true,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
        TextAlign = ContentAlignment.BottomLeft,
        UseMnemonic = false
    };

    private readonly ThemedLabel details = new()
    {
        Secondary = true,
        AutoEllipsis = true,
        Dock = DockStyle.Fill,
        UseMnemonic = false
    };

    private readonly ThemedToolTip toolTip = new();
    private readonly LinkLabel link = new() { AutoSize = true, Text = "Ver vista previa", Anchor = AnchorStyles.Left };

    public PreviewPanel()
    {
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        ColumnCount = 2;
        RowCount = 3;
        ColumnStyles.Add(new ColumnStyle());
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
        RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        RowStyles.Add(new RowStyle(SizeType.Absolute, 21F));

        Controls.Add(picture, 0, 0);
        SetRowSpan(picture, 3);
        Controls.Add(title, 1, 0);
        Controls.Add(details, 1, 1);
        Controls.Add(link, 1, 2);

        picture.Paint += Picture_Paint;
        link.LinkClicked += (_, _) => PreviewRequested?.Invoke(this, EventArgs.Empty);
        Clear();
    }

    public event EventHandler PreviewRequested;

    public void Clear() => Show("Vista previa", Hint, canRequest: true);

    public void ShowLoading() => Show("Obteniendo información...", string.Empty, canRequest: false);

    public void ShowError(string message) => Show("No se pudo obtener la vista previa", message, canRequest: true);

    public void ShowInfo(MediaInfo info)
    {
        List<string> parts = [info.Uploader];

        if (info.IsPlaylist)
        {
            parts.Add($"Lista de {info.EntryCount} vídeos");
        }
        else
        {
            parts.Add(info.Duration is { } duration ? FormatDuration(duration) : null);
            parts.Add(info.Heights.Count > 0 ? $"hasta {info.Heights[0]}p" : null);
        }

        Show(info.Title, string.Join(" · ", parts.Where(part => !string.IsNullOrEmpty(part))), canRequest: false);
    }

    /// <summary>Muestra la miniatura y se queda con ella: la libera al cambiarla.</summary>
    public void SetThumbnail(Image image)
    {
        Image previous = picture.Image;
        picture.Image = image;
        previous?.Dispose();
    }

    internal static string FormatDuration(TimeSpan duration)
    {
        return duration.TotalHours >= 1
            ? $"{(int)duration.TotalHours}:{duration.Minutes:00}:{duration.Seconds:00}"
            : $"{duration.Minutes}:{duration.Seconds:00}";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            picture.Image?.Dispose();
            title.Font.Dispose();
            toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Sin miniatura, un hueco con el símbolo de reproducir.</summary>
    private void Picture_Paint(object sender, PaintEventArgs e)
    {
        if (picture.Image != null)
        {
            return;
        }

        Palette p = Theme.Current;
        Drawing.Box(e.Graphics, picture, picture.ClientRectangle, p.Field, p.Border);

        float size = LogicalToDeviceUnits(16);
        float x = (picture.Width - size * 0.8f) / 2;
        float y = (picture.Height - size) / 2;
        using SolidBrush brush = new(p.DisabledText);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.FillPolygon(brush, [new PointF(x, y), new PointF(x + size * 0.85f, y + size / 2), new PointF(x, y + size)]);
    }

    private void Show(string titleText, string detailsText, bool canRequest)
    {
        title.Text = titleText;
        details.Text = detailsText;
        link.Visible = canRequest;

        // Los textos largos se cortan: se pueden leer enteros al pasar el ratón.
        toolTip.SetToolTip(title, titleText);
        toolTip.SetToolTip(details, detailsText);
        SetThumbnail(null);
    }
}
