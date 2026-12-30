using System.Drawing;
using System.Windows.Forms;

namespace MediaGrab.UI;

/// <summary>
/// Colores y estilos de la aplicación, alineados con el degradado azul del logo.
/// </summary>
internal static class Theme
{
    // El texto necesita tonos más claros sobre fondo oscuro para que se lea bien.
    private static readonly (Color Light, Color Dark) AccentColors = (Color.FromArgb(67, 97, 238), Color.FromArgb(138, 160, 255));
    private static readonly (Color Light, Color Dark) SuccessColors = (Color.FromArgb(16, 124, 16), Color.FromArgb(108, 203, 95));
    private static readonly (Color Light, Color Dark) ErrorColors = (Color.FromArgb(196, 43, 28), Color.FromArgb(255, 138, 128));
    private static readonly (Color Light, Color Dark) WarningColors = (Color.FromArgb(157, 93, 0), Color.FromArgb(252, 185, 65));

    /// <summary>Fondo del botón principal: es igual en los dos temas porque su texto siempre es blanco.</summary>
    public static readonly Color PrimaryBack = AccentColors.Light;
    public static readonly Color AccentHover = Color.FromArgb(54, 82, 214);
    public static readonly Color AccentPressed = Color.FromArgb(43, 67, 186);

    public static bool IsDark { get; private set; }

    public static Color AccentDisabled => IsDark ? Color.FromArgb(52, 60, 98) : Color.FromArgb(178, 190, 240);

    public static Color Accent => Pick(AccentColors);
    public static Color Success => Pick(SuccessColors);
    public static Color Error => Pick(ErrorColors);
    public static Color Warning => Pick(WarningColors);
    public static Color Muted => SystemColors.GrayText;

    /// <summary>
    /// Elige el tema claro u oscuro. Las ventanas que ya estén abiertas se actualizan con <see cref="Refresh"/>.
    /// </summary>
    public static void SetDark(bool dark)
    {
        IsDark = dark;
        Application.SetColorMode(dark ? SystemColorMode.Dark : SystemColorMode.Classic);
    }

    /// <summary>Aplica el tema actual a una ventana abierta, sin cerrarla ni perder su contenido.</summary>
    public static void Refresh(Form form)
    {
        Control focused = form.ActiveControl;
        NativeMethods.SetDarkTitleBar(form, IsDark);

        // Windows solo asigna el tema a un control al crearlo, así que hay que volver a crearlos.
        foreach (Control control in form.Controls)
        {
            NativeMethods.RecreateHandle(control);
        }

        ApplyColors(form);
        form.Invalidate(true);
        focused?.Focus();
    }

    /// <summary>Ajusta los controles que no siguen por sí solos el tema: los enlaces y el fondo de los cuadros de texto.</summary>
    public static void ApplyColors(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            if (control is LinkLabel link)
            {
                link.LinkColor = Accent;
            }
            else if (control is TextBox box)
            {
                // WinForms guarda el pincel del fondo anterior hasta que cambia BackColor.
                box.BackColor = Accent;
                box.ResetBackColor();
            }

            ApplyColors(control);
        }
    }

    /// <summary>Equivalente en el tema actual de un color elegido con el otro tema.</summary>
    public static Color Translate(Color color)
    {
        foreach ((Color Light, Color Dark) pair in new[] { AccentColors, SuccessColors, ErrorColors, WarningColors })
        {
            if (color == pair.Light || color == pair.Dark)
            {
                return Pick(pair);
            }
        }

        return color;
    }

    /// <summary>
    /// Estilo de botón principal: fondo de acento y texto blanco.
    /// </summary>
    public static void ApplyPrimary(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = AccentHover;
        button.FlatAppearance.MouseDownBackColor = AccentPressed;
        button.UseVisualStyleBackColor = false;
        button.ForeColor = Color.White;
        UpdatePrimaryColors(button);

        // Un botón plano deshabilitado pinta texto gris sobre el acento; se aclara el fondo.
        button.EnabledChanged -= OnPrimaryEnabledChanged;
        button.EnabledChanged += OnPrimaryEnabledChanged;
    }

    /// <summary>
    /// Estilo de botón secundario: el aspecto nativo de Windows.
    /// </summary>
    public static void ApplySecondary(Button button)
    {
        button.EnabledChanged -= OnPrimaryEnabledChanged;
        button.FlatStyle = FlatStyle.Standard;
        button.UseVisualStyleBackColor = true;
        button.ForeColor = SystemColors.ControlText;
    }

    private static Color Pick((Color Light, Color Dark) pair) => IsDark ? pair.Dark : pair.Light;

    private static void OnPrimaryEnabledChanged(object sender, System.EventArgs e)
    {
        UpdatePrimaryColors((Button)sender);
    }

    private static void UpdatePrimaryColors(Button button)
    {
        button.BackColor = button.Enabled ? PrimaryBack : AccentDisabled;
    }
}
