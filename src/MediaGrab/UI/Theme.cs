using System;
using System.Drawing;
using System.Windows.Forms;

namespace MediaGrab.UI;

/// <summary>Colores de la ventana en uno de los temas.</summary>
internal sealed record Palette
{
    // Superficies
    public required Color Window { get; init; }
    public required Color Card { get; init; }
    public required Color Field { get; init; }
    public required Color Highlight { get; init; }
    public required Color Border { get; init; }
    public required Color StrongBorder { get; init; }

    // Textos
    public required Color Text { get; init; }
    public required Color Muted { get; init; }
    public required Color DisabledText { get; init; }

    // Botones secundarios
    public required Color Button { get; init; }
    public required Color ButtonHover { get; init; }

    // Botón principal y selección
    public required Color Primary { get; init; }
    public required Color PrimaryHover { get; init; }
    public required Color OnPrimary { get; init; }

    // Casillas marcadas, progreso y borde del campo activo: tienen que distinguirse sin texto encima
    public required Color Active { get; init; }

    // Enlaces y estados
    public required Color Accent { get; init; }
    public required Color Success { get; init; }
    public required Color Warning { get; init; }
    public required Color Error { get; init; }
}

/// <summary>
/// Tema claro u oscuro de la aplicación. Con el contraste alto de Windows se usan los colores del sistema.
/// </summary>
internal static class Theme
{
    private static readonly Palette LightPalette = new()
    {
        Window = Hex(0xF3F5F8),
        Card = Hex(0xFFFFFF),
        Field = Hex(0xF8FAFC),
        Highlight = Hex(0xEAEEF4),
        Border = Hex(0xD9DFE7),
        StrongBorder = Hex(0x7F8B9C),
        Text = Hex(0x1A2230),
        Muted = Hex(0x5B6678),
        DisabledText = Hex(0x98A2B1),
        Button = Hex(0xFFFFFF),
        ButtonHover = Hex(0xEAEEF4),
        Primary = Hex(0x2563EB),
        PrimaryHover = Hex(0x1D4ED8),
        OnPrimary = Color.White,
        Active = Hex(0x2563EB),
        Accent = Hex(0x1D5FD1),
        Success = Hex(0x107C10),
        Warning = Hex(0x9D5D00),
        Error = Hex(0xC42B1C)
    };

    private static readonly Palette DarkPalette = new()
    {
        Window = Hex(0x0F1420),
        Card = Hex(0x171E2C),
        Field = Hex(0x101623),
        Highlight = Hex(0x232D3F),
        Border = Hex(0x2B3546),
        StrongBorder = Hex(0x718097),
        Text = Hex(0xE5E9F0),
        Muted = Hex(0x9AA6B8),
        DisabledText = Hex(0x647086),
        Button = Hex(0x232D3F),
        ButtonHover = Hex(0x2E3A50),
        Primary = Hex(0x2F5187),
        PrimaryHover = Hex(0x3A619E),
        OnPrimary = Hex(0xF1F5FB),
        Active = Hex(0x4A7BC4),
        Accent = Hex(0x6CB0FF),
        Success = Hex(0x5CCB7A),
        Warning = Hex(0xF0B252),
        Error = Hex(0xFF8A80)
    };

    public static bool IsDark { get; private set; }

    public static Palette Current { get; private set; } = LightPalette;

    public static Color Text => Current.Text;
    public static Color Muted => Current.Muted;
    public static Color Accent => Current.Accent;
    public static Color Success => Current.Success;
    public static Color Warning => Current.Warning;
    public static Color Error => Current.Error;

    /// <summary>
    /// Elige el tema claro u oscuro. Las ventanas que ya estén abiertas se actualizan con <see cref="Apply"/>.
    /// </summary>
    public static void SetDark(bool dark)
    {
        IsDark = dark;

        if (SystemInformation.HighContrast)
        {
            Current = CreateHighContrast();
            return;
        }

        Current = dark ? DarkPalette : LightPalette;
        ToolStripManager.Renderer = new MenuRenderer();
    }

    /// <summary>Pone los colores del tema en una ventana y en todo lo que contiene.</summary>
    public static void Apply(Form form)
    {
        form.BackColor = Current.Window;
        form.ForeColor = Current.Text;
        WhenCreated(form, ApplyTitleBar);
        ApplyToChildren(form);
        form.Invalidate(true);
    }

    /// <summary>Equivalente en el tema actual de un color elegido con otro.</summary>
    public static Color Translate(Color color, Palette previous)
    {
        return color == previous.Success ? Current.Success
            : color == previous.Warning ? Current.Warning
            : color == previous.Error ? Current.Error
            : color == previous.Accent ? Current.Accent
            : Current.Text;
    }

    /// <summary>Mezcla dos colores: con <paramref name="amount"/> 0 queda el fondo y con 1, el color.</summary>
    public static Color Blend(Color back, Color color, float amount)
    {
        return Color.FromArgb(
            (int)(back.R + (color.R - back.R) * amount),
            (int)(back.G + (color.G - back.G) * amount),
            (int)(back.B + (color.B - back.B) * amount));
    }

    private static void ApplyToChildren(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            switch (control)
            {
                case Card:
                    control.BackColor = Current.Card;
                    break;
                case FieldFrame:
                    control.BackColor = Current.Field;
                    break;
                case TextBoxBase or ListView or ComboBox:
                    control.BackColor = Current.Field;
                    control.ForeColor = Current.Text;
                    if (control is not ComboBox)
                    {
                        WhenCreated(control, ApplyScrollBars);
                    }
                    break;
                case ToolStrip:
                    control.BackColor = Current.Window;
                    control.ForeColor = Current.Text;
                    break;
                case LinkLabel link:
                    link.LinkColor = Current.Accent;
                    link.ActiveLinkColor = Current.Text;
                    link.DisabledLinkColor = Current.DisabledText;
                    break;
                case ThemedLabel { Secondary: true }:
                    control.ForeColor = Current.Muted;
                    break;
            }

            ApplyToChildren(control);
        }
    }

    /// <summary>
    /// Ejecuta la acción cuando el control tenga ventana nativa, y cada vez que Windows Forms la vuelva a crear.
    /// </summary>
    private static void WhenCreated(Control control, EventHandler action)
    {
        control.HandleCreated -= action;
        control.HandleCreated += action;

        if (control.IsHandleCreated)
        {
            action(control, EventArgs.Empty);
        }
    }

    private static void ApplyTitleBar(object sender, EventArgs e)
    {
        Color? caption = SystemInformation.HighContrast ? null : Current.Window;
        NativeMethods.SetTitleBar((Form)sender, IsDark, caption);
    }

    private static void ApplyScrollBars(object sender, EventArgs e)
    {
        NativeMethods.SetScrollBarTheme(((Control)sender).Handle, IsDark);
    }

    private static Palette CreateHighContrast() => new()
    {
        Window = SystemColors.Window,
        Card = SystemColors.Window,
        Field = SystemColors.Window,
        Highlight = SystemColors.Window,
        Border = SystemColors.WindowText,
        StrongBorder = SystemColors.WindowText,
        Text = SystemColors.WindowText,
        Muted = SystemColors.WindowText,
        DisabledText = SystemColors.GrayText,
        Button = SystemColors.Window,
        ButtonHover = SystemColors.Window,
        Primary = SystemColors.Highlight,
        PrimaryHover = SystemColors.Highlight,
        OnPrimary = SystemColors.HighlightText,
        Active = SystemColors.Highlight,
        Accent = SystemColors.HotTrack,
        Success = SystemColors.WindowText,
        Warning = SystemColors.WindowText,
        Error = SystemColors.WindowText
    };

    private static Color Hex(int rgb) => Color.FromArgb(255, Color.FromArgb(rgb));
}
