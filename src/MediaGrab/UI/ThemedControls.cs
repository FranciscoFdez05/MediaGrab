using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MediaGrab.UI;

// Controles de Windows Forms dibujados con los colores del tema. Conservan el comportamiento
// original: teclado, lectores de pantalla y eventos.

/// <summary>Dibujo común de los controles.</summary>
internal static class Drawing
{
    public const int Radius = 6;
    public const int CardRadius = 8;

    public static void Box(Graphics graphics, Control control, Rectangle bounds, Color fill, Color border, int radius = Radius)
    {
        bounds.Width--;
        bounds.Height--;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        int diameter = Math.Min(control.LogicalToDeviceUnits(radius * 2), Math.Min(bounds.Width, bounds.Height));
        SmoothingMode previous = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using SolidBrush brush = new(fill);
        using Pen pen = new(border);
        graphics.FillRoundedRectangle(brush, bounds, new Size(diameter, diameter));
        graphics.DrawRoundedRectangle(pen, bounds, new Size(diameter, diameter));
        graphics.SmoothingMode = previous;
    }

    /// <summary>Marca de verificación, proporcional al cuadro.</summary>
    public static void Check(Graphics graphics, RectangleF box, Color color)
    {
        SmoothingMode previous = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using Pen pen = new(color, box.Width / 9f);
        graphics.DrawLines(pen,
        [
            new PointF(box.X + box.Width * 0.24f, box.Y + box.Height * 0.50f),
            new PointF(box.X + box.Width * 0.42f, box.Y + box.Height * 0.67f),
            new PointF(box.X + box.Width * 0.74f, box.Y + box.Height * 0.31f)
        ]);
        graphics.SmoothingMode = previous;
    }

    /// <summary>Flecha de las listas y los paneles desplegables: hacia arriba cuando están abiertos.</summary>
    public static void Arrow(Graphics graphics, Control control, Rectangle bounds, Color color, bool up = false)
    {
        int size = control.LogicalToDeviceUnits(4);
        int x = bounds.X + bounds.Width / 2;
        int y = bounds.Y + (bounds.Height - size) / 2;
        SmoothingMode previous = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using Pen pen = new(color, control.LogicalToDeviceUnits(1) * 1.4f);
        int tip = up ? y : y + size;
        int ends = up ? y + size : y;
        graphics.DrawLines(pen, [new Point(x - size, ends), new Point(x, tip), new Point(x + size, ends)]);
        graphics.SmoothingMode = previous;
    }
}

/// <summary>Flecha que acompaña al texto de un botón que abre y cierra un panel.</summary>
internal enum ButtonArrow
{
    None,
    Down,
    Up
}

[DesignerCategory("Code")]
internal sealed class ThemedButton : Button
{
    private const int ArrowWidth = 18;

    private bool hovered;
    private bool pressed;
    private ButtonArrow arrow;

    /// <summary>Botón principal de la ventana: fondo de acento.</summary>
    [DefaultValue(false)]
    public bool Primary { get; set; }

    [DefaultValue(ButtonArrow.None)]
    public ButtonArrow Arrow
    {
        get => arrow;
        set
        {
            arrow = value;
            Invalidate();
        }
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        Size text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.SingleLine);
        return new Size(
            Math.Max(MinimumSize.Width, text.Width + LogicalToDeviceUnits(arrow == ButtonArrow.None ? 20 : 20 + ArrowWidth)),
            Math.Max(MinimumSize.Height, text.Height + LogicalToDeviceUnits(10)));
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        hovered = true;
        base.OnMouseEnter(e);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        hovered = false;
        base.OnMouseLeave(e);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        pressed = e.Button == MouseButtons.Left;
        base.OnMouseDown(e);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        pressed = false;
        base.OnMouseUp(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Palette p = Theme.Current;
        e.Graphics.Clear(Parent?.BackColor ?? p.Card);

        (Color back, Color border, Color text) = (Enabled, Primary) switch
        {
            (false, _) => (Theme.Blend(p.Card, p.Highlight, 0.5f), p.Border, p.DisabledText),
            (_, true) => hovered ? (p.PrimaryHover, p.PrimaryHover, p.OnPrimary) : (p.Primary, p.Primary, p.OnPrimary),
            _ => (hovered ? p.ButtonHover : p.Button, hovered ? p.StrongBorder : p.Border, p.Text)
        };

        if (pressed && hovered && Enabled)
        {
            back = Theme.Blend(back, Theme.IsDark ? Color.White : Color.Black, 0.08f);
        }

        Drawing.Box(e.Graphics, this, ClientRectangle, back, border);

        Rectangle textBounds = ClientRectangle;
        if (arrow != ButtonArrow.None)
        {
            // La flecha queda fija a la derecha aunque el texto cambie de largo.
            int arrowWidth = LogicalToDeviceUnits(ArrowWidth);
            int margin = LogicalToDeviceUnits(6);
            textBounds.Width -= arrowWidth + margin / 2;
            Drawing.Arrow(e.Graphics, this, new Rectangle(Width - arrowWidth - margin, 0, arrowWidth, Height),
                Enabled && !hovered ? Theme.Muted : text, arrow == ButtonArrow.Up);
        }

        TextRenderer.DrawText(e.Graphics, Text, Font, textBounds, text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

        if (Focused && ShowFocusCues)
        {
            int margin = LogicalToDeviceUnits(2);
            Drawing.Box(e.Graphics, this, Rectangle.Inflate(ClientRectangle, -margin, -margin), Color.Transparent, text, Drawing.Radius - 2);
        }
    }
}

/// <summary>Medidas y dibujo comunes de las casillas y los botones de opción.</summary>
internal static class ToggleDrawing
{
    private const int GlyphSize = 16;
    private const int Gap = 7;

    public static Size Measure(ButtonBase control)
    {
        Size text = TextRenderer.MeasureText(control.Text, control.Font, Size.Empty, TextFormatFlags.NoPadding);
        return new Size(
            text.Width + control.LogicalToDeviceUnits(GlyphSize + Gap + 3),
            Math.Max(text.Height, control.LogicalToDeviceUnits(GlyphSize)) + control.LogicalToDeviceUnits(4));
    }

    public static void Paint(Graphics graphics, ButtonBase control, bool isChecked, bool isRound, bool hovered, bool showFocus)
    {
        Palette p = Theme.Current;
        graphics.Clear(control.Parent?.BackColor ?? p.Card);

        int size = control.LogicalToDeviceUnits(GlyphSize);
        Rectangle box = new(0, (control.Height - size) / 2, size, size);
        Color fill = isChecked ? control.Enabled ? p.Active : p.DisabledText
            : hovered && control.Enabled ? p.Highlight : p.Field;
        Color border = isChecked ? fill : control.Enabled ? p.StrongBorder : p.Border;
        Color mark = control.Enabled ? p.OnPrimary : p.Card;
        Drawing.Box(graphics, control, box, fill, border, isRound ? GlyphSize / 2 : 3);

        if (isChecked && isRound)
        {
            float dot = size * 0.4f;
            using SolidBrush brush = new(mark);
            SmoothingMode previous = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.FillEllipse(brush, box.X + (size - 1 - dot) / 2, box.Y + (size - 1 - dot) / 2, dot, dot);
            graphics.SmoothingMode = previous;
        }
        else if (isChecked)
        {
            Drawing.Check(graphics, box, mark);
        }

        int x = size + control.LogicalToDeviceUnits(Gap);
        TextRenderer.DrawText(graphics, control.Text, control.Font, new Rectangle(x, 0, control.Width - x, control.Height),
            control.Enabled ? p.Text : p.DisabledText,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);

        if (showFocus)
        {
            ControlPaint.DrawFocusRectangle(graphics, new Rectangle(x - 2, 1, control.Width - x + 2, control.Height - 2), p.Text, p.Card);
        }
    }
}

[DesignerCategory("Code")]
internal sealed class ThemedCheckBox : CheckBox
{
    private bool hovered;

    public override Size GetPreferredSize(Size proposedSize) => ToggleDrawing.Measure(this);

    protected override void OnMouseEnter(EventArgs e)
    {
        hovered = true;
        base.OnMouseEnter(e);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        hovered = false;
        base.OnMouseLeave(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        ToggleDrawing.Paint(e.Graphics, this, Checked, isRound: false, hovered, Focused && ShowFocusCues);
    }
}

[DesignerCategory("Code")]
internal sealed class ThemedRadioButton : RadioButton
{
    private bool hovered;

    public override Size GetPreferredSize(Size proposedSize) => ToggleDrawing.Measure(this);

    protected override void OnMouseEnter(EventArgs e)
    {
        hovered = true;
        base.OnMouseEnter(e);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        hovered = false;
        base.OnMouseLeave(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        ToggleDrawing.Paint(e.Graphics, this, Checked, isRound: true, hovered, Focused && ShowFocusCues);
    }
}

/// <summary>Lista desplegable sin edición.</summary>
[DesignerCategory("Code")]
internal sealed class ThemedComboBox : ComboBox
{
    private const TextFormatFlags TextFlags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
        | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

    private const int ListItemHeight = 30;

    private readonly DropDownListFrame listFrame = new();
    private bool hovered;
    private int openedIndex = -1;

    public ThemedComboBox()
    {
        // La altura de la lista se calcula al abrirla.
        IntegralHeight = false;
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        // La altura tiene que conocerse antes de repartir el espacio de la ventana.
        UpdateItemHeight();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateItemHeight();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        UpdateItemHeight();
    }

    protected override void OnDropDown(EventArgs e)
    {
        openedIndex = SelectedIndex;

        // Las filas de la lista son más altas que el campo, que comparte ItemHeight con ellas.
        int itemHeight = LogicalToDeviceUnits(ListItemHeight);
        NativeMethods.SetDropDownItemHeight(this, itemHeight);
        int visibleItems = Math.Clamp(Items.Count, 1, MaxDropDownItems);
        DropDownHeight = listFrame.Attach(this, itemHeight * visibleItems);

        base.OnDropDown(e);
        Invalidate();
    }

    protected override void OnDropDownClosed(EventArgs e)
    {
        base.OnDropDownClosed(e);
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        hovered = true;
        base.OnMouseEnter(e);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        hovered = false;
        base.OnMouseLeave(e);
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnSelectedIndexChanged(EventArgs e)
    {
        base.OnSelectedIndexChanged(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Palette p = Theme.Current;
        e.Graphics.Clear(Parent?.BackColor ?? p.Card);
        Color border = !Enabled ? p.Border : Focused || DroppedDown ? p.Active : hovered ? p.StrongBorder : p.Border;
        Drawing.Box(e.Graphics, this, ClientRectangle, hovered && Enabled ? p.Highlight : p.Field, border);

        int margin = LogicalToDeviceUnits(8);
        int arrow = LogicalToDeviceUnits(26);
        TextRenderer.DrawText(e.Graphics, GetItemText(SelectedItem), Font, new Rectangle(margin, 0, Width - margin - arrow, Height),
            Enabled ? p.Text : p.DisabledText, TextFlags);
        Drawing.Arrow(e.Graphics, this, new Rectangle(Width - arrow, 0, arrow, Height), Enabled ? p.Muted : p.DisabledText, DroppedDown);
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0)
        {
            return;
        }

        Palette p = Theme.Current;
        bool selected = (e.State & DrawItemState.Selected) != 0;
        using SolidBrush brush = new(p.Card);
        e.Graphics.FillRectangle(brush, e.Bounds);
        if (selected)
        {
            Drawing.Box(e.Graphics, this, Rectangle.Inflate(e.Bounds, 0, -LogicalToDeviceUnits(1)), p.Primary, p.Primary, 4);
        }

        // La marca señala la opción que estaba elegida al abrir la lista.
        int margin = LogicalToDeviceUnits(8);
        int check = LogicalToDeviceUnits(16);
        Rectangle text = Rectangle.FromLTRB(e.Bounds.Left + margin, e.Bounds.Top, e.Bounds.Right - margin - check, e.Bounds.Bottom);
        TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, text, selected ? p.OnPrimary : p.Text, TextFlags);
        if (e.Index == openedIndex)
        {
            Drawing.Check(e.Graphics, new RectangleF(text.Right + margin / 2f, e.Bounds.Top + (e.Bounds.Height - check) / 2f, check, check),
                selected ? p.OnPrimary : p.Accent);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            listFrame.ReleaseHandle();
        }

        base.Dispose(disposing);
    }

    /// <summary>Con el borde que añade Windows queda a la misma altura que los botones.</summary>
    private void UpdateItemHeight() => ItemHeight = LogicalToDeviceUnits(24);
}

/// <summary>
/// Marco de la lista que abre un desplegable, que es una ventana aparte: deja un margen alrededor
/// de las opciones y sustituye el borde de Windows por uno con los colores del tema.
/// </summary>
internal sealed class DropDownListFrame : NativeWindow
{
    private const int WM_WINDOWPOSCHANGING = 0x0046;
    private const int WM_NCCALCSIZE = 0x0083;
    private const int WM_NCPAINT = 0x0085;
    private const int WM_PRINT = 0x0317;
    private const int LogicalPadding = 4;

    /// <summary>Borde de un píxel que Windows reserva por su cuenta.</summary>
    private const int SystemBorder = 1;

    private int padding;
    private int heightWithoutPadding;
    private int comboTop;
    private bool rounded;

    /// <summary>Prepara la lista antes de mostrarla y devuelve su altura con el marco.</summary>
    public int Attach(ComboBox combo, int contentHeight)
    {
        IntPtr list = NativeMethods.GetDropDownList(combo);
        if (list == IntPtr.Zero)
        {
            return contentHeight + SystemBorder * 2;
        }

        padding = combo.LogicalToDeviceUnits(LogicalPadding);
        heightWithoutPadding = contentHeight + SystemBorder * 2;
        comboTop = combo.PointToScreen(Point.Empty).Y;
        if (Handle != list)
        {
            ReleaseHandle();
            AssignHandle(list);
        }

        NativeMethods.SetScrollBarTheme(list, Theme.IsDark);
        rounded = NativeMethods.TrySetRoundedFrame(list, Theme.Current.StrongBorder);
        NativeMethods.RefreshFrame(list);
        return heightWithoutPadding + padding * 2;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_NCCALCSIZE)
        {
            NativeMethods.DeflateClientArea(m.LParam, padding);
        }
        else if (m.Msg == WM_WINDOWPOSCHANGING)
        {
            // Windows ajusta la lista a sus filas sin contar el margen, y aparecería una barra de desplazamiento.
            NativeMethods.GrowWindow(m.LParam, heightWithoutPadding, padding * 2, comboTop);
        }

        base.WndProc(ref m);

        if (m.Msg == WM_NCPAINT)
        {
            NativeMethods.PaintFrame(Handle, Paint);
        }
        else if (m.Msg == WM_PRINT && m.WParam != IntPtr.Zero)
        {
            // Windows usa este mensaje para la animación de apertura.
            using Graphics graphics = Graphics.FromHdc(m.WParam);
            Paint(graphics, NativeMethods.GetWindowSize(Handle));
        }
    }

    private void Paint(Graphics graphics, Size size)
    {
        Palette p = Theme.Current;
        int width = padding + SystemBorder;
        using SolidBrush brush = new(p.Card);
        graphics.FillRectangle(brush, 0, 0, size.Width, width);
        graphics.FillRectangle(brush, 0, size.Height - width, size.Width, width);
        graphics.FillRectangle(brush, 0, 0, width, size.Height);
        graphics.FillRectangle(brush, size.Width - width, 0, width, size.Height);

        // En Windows 11 el borde redondeado lo dibuja el propio sistema.
        if (!rounded)
        {
            using Pen pen = new(p.StrongBorder);
            graphics.DrawRectangle(pen, 0, 0, size.Width - 1, size.Height - 1);
        }
    }
}

/// <summary>
/// Borde redondeado para un campo de texto, que queda centrado dentro, o para una lista acoplada.
/// </summary>
[DesignerCategory("Code")]
internal sealed class FieldFrame : Panel
{
    public FieldFrame()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        e.Control.GotFocus += (_, _) => Invalidate();
        e.Control.LostFocus += (_, _) => Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (Controls.Count > 0 && Controls[0] is { Dock: DockStyle.None } field)
        {
            int margin = LogicalToDeviceUnits(8);
            field.SetBounds(margin, (Height - field.Height) / 2, Math.Max(0, Width - margin * 2), field.Height);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Controls.Count > 0)
        {
            Controls[0].Focus();
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        Palette p = Theme.Current;
        bool active = Controls.Count > 0 && Controls[0] is TextBox { Focused: true };
        e.Graphics.Clear(Parent?.BackColor ?? p.Card);
        Drawing.Box(e.Graphics, this, ClientRectangle, p.Field, active ? p.Active : p.Border);
    }
}

/// <summary>
/// Campo con un texto de ayuda mientras está vacío. El de Windows Forms usa un gris fijo que no se lee en el tema oscuro.
/// </summary>
[DesignerCategory("Code")]
internal sealed class PromptTextBox : TextBox
{
    private const int WM_PAINT = 0x000F;

    private string prompt = string.Empty;

    public PromptTextBox()
    {
        BorderStyle = BorderStyle.None;
    }

    [DefaultValue("")]
    public string Prompt
    {
        get => prompt;
        set
        {
            prompt = value;
            AccessibleDescription = value;
            Invalidate();
        }
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == WM_PAINT && TextLength == 0 && prompt.Length > 0)
        {
            using Graphics graphics = CreateGraphics();
            TextRenderer.DrawText(graphics, prompt, Font, ClientRectangle, Theme.Muted, BackColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }
}

/// <summary>Etiqueta que también se lee desactivada: Windows Forms la oscurece y se pierde en el tema oscuro.</summary>
[DesignerCategory("Code")]
internal sealed class ThemedLabel : Label
{
    /// <summary>Texto secundario, más apagado que el normal.</summary>
    [DefaultValue(false)]
    public bool Secondary { get; set; }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Enabled)
        {
            base.OnPaint(e);
            return;
        }

        TextFormatFlags vertical = TextAlign switch
        {
            ContentAlignment.BottomLeft => TextFormatFlags.Bottom,
            ContentAlignment.MiddleLeft => TextFormatFlags.VerticalCenter,
            _ => TextFormatFlags.Top
        };
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Theme.Current.DisabledText,
            vertical | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Grupo de controles sobre una superficie redondeada, con el título dentro.</summary>
[DesignerCategory("Code")]
internal sealed class Card : GroupBox
{
    private Font titleFont;

    public Card()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnFontChanged(EventArgs e)
    {
        titleFont?.Dispose();
        titleFont = null;
        base.OnFontChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Palette p = Theme.Current;
        e.Graphics.Clear(Parent?.BackColor ?? p.Window);
        Drawing.Box(e.Graphics, this, ClientRectangle, p.Card, p.Border, Drawing.CardRadius);
        titleFont ??= new Font(Font, FontStyle.Bold);
        TextRenderer.DrawText(e.Graphics, Text, titleFont,
            new Point(Padding.Left + LogicalToDeviceUnits(3), LogicalToDeviceUnits(9)), p.Text, TextFormatFlags.NoPadding);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            titleFont?.Dispose();
        }

        base.Dispose(disposing);
    }
}

/// <summary>Barra de progreso fina, de 0 a 100, con una animación para las esperas sin porcentaje.</summary>
[DesignerCategory("Code")]
internal sealed class ThemedProgressBar : Control
{
    public const int Maximum = 100;

    private const float SegmentWidth = 0.3f;

    private readonly Timer timer = new() { Interval = 30 };
    private float position;
    private int value;

    public ThemedProgressBar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        AccessibleRole = AccessibleRole.ProgressBar;
        AccessibleName = "Progreso de la descarga";
        timer.Tick += (_, _) =>
        {
            position = (position + 0.02f) % 1f;
            Invalidate();
        };
    }

    [DefaultValue(0)]
    public int Value
    {
        get => value;
        set
        {
            this.value = Math.Clamp(value, 0, Maximum);
            AccessibleDescription = $"{this.value} %";
            Invalidate();
        }
    }

    [DefaultValue(false)]
    public bool Indeterminate
    {
        get => timer.Enabled;
        set
        {
            if (timer.Enabled != value)
            {
                position = 0;
                timer.Enabled = value;
                Invalidate();
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Palette p = Theme.Current;
        e.Graphics.Clear(Parent?.BackColor ?? p.Card);
        Drawing.Box(e.Graphics, this, ClientRectangle, p.Highlight, p.Highlight, Height);

        Rectangle bar = ClientRectangle;
        if (Indeterminate)
        {
            // El tramo entra por la izquierda y sale por la derecha.
            int width = (int)(Width * SegmentWidth);
            bar = Rectangle.Intersect(bar, new Rectangle((int)((Width + width) * position) - width, 0, width, Height));
        }
        else
        {
            bar.Width = value == 0 ? 0 : Math.Max(Height, Width * value / Maximum);
        }

        Drawing.Box(e.Graphics, this, bar, p.Active, p.Active, Height);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
        }

        base.Dispose(disposing);
    }
}

/// <summary>Lista en columnas que no parpadea al actualizarse, con un mensaje mientras está vacía.</summary>
[DesignerCategory("Code")]
internal sealed class ThemedListView : ListView
{
    private const int WM_PAINT = 0x000F;
    private const int WM_NCCALCSIZE = 0x0083;
    private const int LVM_DELETEITEM = 0x1008;
    private const int LVM_DELETEALLITEMS = 0x1009;
    private const int LVM_INSERTITEMW = 0x104D;

    public ThemedListView()
    {
        View = View.Details;
        FullRowSelect = true;
        HeaderStyle = ColumnHeaderStyle.Nonclickable;
        ShowItemToolTips = true;
        BorderStyle = BorderStyle.None;
        DoubleBuffered = true;
        OwnerDraw = true;
    }

    [DefaultValue("")]
    public string EmptyText { get; set; } = string.Empty;

    protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
    {
        Palette p = Theme.Current;
        using SolidBrush brush = new(p.Field);
        using Pen pen = new(p.Border);
        e.Graphics.FillRectangle(brush, e.Bounds);
        e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        TextRenderer.DrawText(e.Graphics, e.Header.Text, Font, CellText(e.Bounds), p.Muted,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }

    protected override void OnDrawItem(DrawListViewItemEventArgs e)
    {
        // Las celdas se dibujan en OnDrawSubItem.
    }

    protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
    {
        Palette p = Theme.Current;
        bool selected = e.Item.Selected;
        using SolidBrush brush = new(selected ? Focused ? p.Primary : p.Highlight : p.Field);
        e.Graphics.FillRectangle(brush, e.Bounds);
        TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Font, CellText(e.Bounds), selected && Focused ? p.OnPrimary : e.Item.ForeColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_NCCALCSIZE)
        {
            // Las columnas se ajustan al ancho: Windows deja a veces una barra horizontal que no hace falta.
            NativeMethods.HideHorizontalScrollBar(Handle);
        }

        base.WndProc(ref m);

        if (m.Msg is LVM_INSERTITEMW or LVM_DELETEITEM or LVM_DELETEALLITEMS)
        {
            // Al pasar de vacía a no vacía, o al revés, hay que borrar o pintar el mensaje.
            Invalidate();
        }
        else if (m.Msg == WM_PAINT)
        {
            PaintEmptyArea();
        }
    }

    /// <summary>Tapa las líneas de columna que Windows dibuja bajo la última fila y, si no hay filas, escribe el mensaje.</summary>
    private void PaintEmptyArea()
    {
        int top = Items.Count > 0 ? Items[^1].Bounds.Bottom
            : Columns.Count > 0 ? NativeMethods.GetHeaderHeight(this)
            : 0;
        Rectangle area = Rectangle.FromLTRB(0, top, ClientSize.Width, ClientSize.Height);
        if (area.Height <= 0)
        {
            return;
        }

        using Graphics graphics = CreateGraphics();
        using SolidBrush brush = new(Theme.Current.Field);
        graphics.FillRectangle(brush, area);

        if (Items.Count == 0 && !string.IsNullOrEmpty(EmptyText))
        {
            TextRenderer.DrawText(graphics, EmptyText, Font, area, Theme.Muted, Theme.Current.Field,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }
    }

    private Rectangle CellText(Rectangle bounds) => Rectangle.Inflate(bounds, -LogicalToDeviceUnits(6), 0);
}

/// <summary>Ayuda emergente con los colores del tema.</summary>
[DesignerCategory("Code")]
internal sealed class ThemedToolTip : ToolTip
{
    public ThemedToolTip()
    {
        Initialize();
    }

    public ThemedToolTip(IContainer container)
        : base(container)
    {
        Initialize();
    }

    private void Initialize()
    {
        OwnerDraw = true;
        Draw += (_, e) =>
        {
            Palette p = Theme.Current;
            using SolidBrush brush = new(p.Card);
            using Pen pen = new(p.Border);
            e.Graphics.FillRectangle(brush, e.Bounds);
            e.Graphics.DrawRectangle(pen, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);
            TextRenderer.DrawText(e.Graphics, e.ToolTipText, e.Font, e.Bounds, p.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        };
    }
}

/// <summary>Estado de la aplicación en la barra de menú: un punto y un texto del color de <see cref="ToolStripItem.ForeColor"/>.</summary>
[DesignerCategory("Code")]
internal sealed class StatusPill : ToolStripLabel
{
    public override Size GetPreferredSize(Size constrainingSize)
    {
        Size text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding);
        return new Size(text.Width + Scale(34), text.Height + Scale(9));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Owner == null)
        {
            return;
        }

        Color back = Owner.BackColor;
        Rectangle bounds = new(Point.Empty, Size);
        Drawing.Box(e.Graphics, Owner, bounds, Theme.Blend(back, ForeColor, 0.10f), Theme.Blend(back, ForeColor, 0.35f), 12);

        int dot = Scale(8);
        int margin = Scale(10);
        SmoothingMode previous = e.Graphics.SmoothingMode;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using SolidBrush brush = new(ForeColor);
        e.Graphics.FillEllipse(brush, margin, (Height - dot) / 2f, dot, dot);
        e.Graphics.SmoothingMode = previous;

        int x = margin + dot + Scale(6);
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(x, 0, Width - x, Height), ForeColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
    }

    private int Scale(int value) => Owner?.LogicalToDeviceUnits(value) ?? value;
}
