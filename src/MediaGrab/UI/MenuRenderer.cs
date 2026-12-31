using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MediaGrab.UI;

/// <summary>
/// Dibuja la barra de menú con fondo liso, resaltado redondeado e iconos suavizados, según el tema actual.
/// </summary>
internal sealed class MenuRenderer : ToolStripProfessionalRenderer
{
    /// <summary>Fuente de iconos incluida en Windows 10 y 11.</summary>
    public const string IconFontName = "Segoe MDL2 Assets";

    private const int LogicalCornerRadius = 4;

    public MenuRenderer()
    {
        RoundedEdges = false;
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        Color color = e.ToolStrip is ToolStripDropDown ? Theme.Current.Card : e.ToolStrip.BackColor;
        using var brush = new SolidBrush(color);
        e.Graphics.FillRectangle(brush, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        // La barra de menú no lleva borde; los menús desplegados, sí, y la de estado, una línea arriba.
        if (e.ToolStrip is ToolStripDropDown)
        {
            using var pen = new Pen(Theme.Current.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }
        else if (e.ToolStrip is StatusStrip)
        {
            using var pen = new Pen(Theme.Current.Border);
            e.Graphics.DrawLine(pen, 0, 0, e.ToolStrip.Width, 0);
        }
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
    {
        // Sin la franja lateral de los menús antiguos.
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        bool isOpen = e.Item is ToolStripMenuItem { DropDown.Visible: true, HasDropDownItems: true };
        if (!e.Item.Enabled || (!e.Item.Selected && !e.Item.Pressed && !isOpen))
        {
            return;
        }

        var bounds = new Rectangle(Point.Empty, e.Item.Size);
        if (e.Item.IsOnDropDown)
        {
            bounds.Inflate(-e.ToolStrip.LogicalToDeviceUnits(3), -1);
        }

        bounds.Width--;
        bounds.Height--;

        SmoothingMode previous = e.Graphics.SmoothingMode;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath path = RoundedRectangle(bounds, e.ToolStrip.LogicalToDeviceUnits(LogicalCornerRadius)))
        using (var brush = new SolidBrush(e.Item.Pressed ? Theme.Blend(Theme.Current.Highlight, Theme.Text, 0.08f) : Theme.Current.Highlight))
        {
            e.Graphics.FillPath(brush, path);
        }

        e.Graphics.SmoothingMode = previous;
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (e.TextFont?.Name != IconFontName)
        {
            // Los textos de la barra de estado eligen su propio color.
            e.TextColor = !e.Item.Enabled ? Theme.Current.DisabledText
                : e.Item is ToolStripStatusLabel label ? label.IsLink ? label.LinkColor : label.ForeColor
                : Theme.Text;
            base.OnRenderItemText(e);
            return;
        }

        // ClearType deja bordes de color en los iconos: se dibujan con suavizado en grises y centrados.
        TextRenderingHint previous = e.Graphics.TextRenderingHint;
        e.Graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
        using (var brush = new SolidBrush(e.Item.Selected ? Theme.Accent : Theme.Text))
        using (var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        })
        {
            e.Graphics.DrawString(e.Text, e.TextFont, brush, new RectangleF(PointF.Empty, e.Item.Size), format);
        }

        e.Graphics.TextRenderingHint = previous;
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        Drawing.Check(e.Graphics, e.ImageRectangle, e.Item.Enabled ? Theme.Accent : Theme.Current.DisabledText);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        int margin = e.ToolStrip.LogicalToDeviceUnits(8);
        int y = e.Item.Height / 2;
        using var pen = new Pen(Theme.Current.Border);
        e.Graphics.DrawLine(pen, margin, y, e.Item.Width - margin, y);
    }

    private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
    {
        int diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
