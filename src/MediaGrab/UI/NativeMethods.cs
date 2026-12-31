using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MediaGrab.UI;

/// <summary>
/// Funciones de Windows que WinForms no expone directamente.
/// </summary>
internal static partial class NativeMethods
{
    private const uint FLASHW_ALL = 0x3;
    private const uint FLASHW_TIMERNOFG = 0xC;
    private const uint DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const uint DWMWA_CAPTION_COLOR = 35;
    private const uint DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const uint DWMWA_BORDER_COLOR = 34;
    private const int DWMWCP_ROUND = 2;
    private const int DWMWA_COLOR_DEFAULT = -1;
    private const int CB_SETITEMHEIGHT = 0x0153;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_FRAMECHANGED = 0x0020;
    private const int GWL_STYLE = -16;
    private const int WS_HSCROLL = 0x00100000;
    private const int LVM_GETHEADER = 0x101F;

    /// <summary>
    /// Hace parpadear el botón de la barra de tareas hasta que el usuario vuelva a la ventana.
    /// </summary>
    public static void FlashUntilActive(Form form)
    {
        FLASHWINFO info = new()
        {
            cbSize = (uint)Marshal.SizeOf<FLASHWINFO>(),
            hwnd = form.Handle,
            dwFlags = FLASHW_ALL | FLASHW_TIMERNOFG,
            uCount = uint.MaxValue,
            dwTimeout = 0
        };

        FlashWindowEx(ref info);
    }

    /// <summary>
    /// Cambia el tema y el color de la barra de título; sin color, se usa el de Windows.
    /// Las versiones de Windows sin soporte lo ignoran.
    /// </summary>
    public static void SetTitleBar(Form form, bool dark, Color? color)
    {
        int darkMode = dark ? 1 : 0;
        int caption = color is { } value ? ColorTranslator.ToWin32(value) : DWMWA_COLOR_DEFAULT;
        _ = DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));
        _ = DwmSetWindowAttribute(form.Handle, DWMWA_CAPTION_COLOR, ref caption, sizeof(int));
    }

    /// <summary>Barras de desplazamiento claras u oscuras en un control de Windows.</summary>
    public static void SetScrollBarTheme(IntPtr handle, bool dark)
    {
        _ = SetWindowTheme(handle, dark ? "DarkMode_Explorer" : "Explorer", null);
    }

    /// <summary>Lista que abre un desplegable, que es una ventana aparte.</summary>
    public static IntPtr GetDropDownList(ComboBox combo)
    {
        COMBOBOXINFO info = new() { cbSize = (uint)Marshal.SizeOf<COMBOBOXINFO>() };
        return GetComboBoxInfo(combo.Handle, ref info) ? info.hwndList : IntPtr.Zero;
    }

    /// <summary>Altura de las filas de la lista, sin cambiar la del campo.</summary>
    public static void SetDropDownItemHeight(ComboBox combo, int height)
    {
        _ = SendMessage(combo.Handle, CB_SETITEMHEIGHT, 0, height);
    }

    /// <summary>Esquinas redondeadas y color del borde. Devuelve false si Windows no lo admite (antes de Windows 11).</summary>
    public static bool TrySetRoundedFrame(IntPtr handle, Color border)
    {
        int corners = DWMWCP_ROUND;
        int color = ColorTranslator.ToWin32(border);
        return DwmSetWindowAttribute(handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref corners, sizeof(int)) == 0
            && DwmSetWindowAttribute(handle, DWMWA_BORDER_COLOR, ref color, sizeof(int)) == 0;
    }

    /// <summary>Hace que la ventana vuelva a calcular su marco.</summary>
    public static void RefreshFrame(IntPtr handle)
    {
        _ = SetWindowPos(handle, 0, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
    }

    /// <summary>Reduce el rectángulo que recibe WM_NCCALCSIZE, que es lo primero que hay en <paramref name="lParam"/>.</summary>
    public static void DeflateClientArea(IntPtr lParam, int amount)
    {
        RECT bounds = Marshal.PtrToStructure<RECT>(lParam);
        bounds.left += amount;
        bounds.top += amount;
        bounds.right -= amount;
        bounds.bottom -= amount;
        Marshal.StructureToPtr(bounds, lParam, false);
    }

    /// <summary>
    /// Aumenta la altura que recibe WM_WINDOWPOSCHANGING si es la indicada. Una ventana que se abre
    /// por encima de <paramref name="anchorTop"/> crece hacia arriba.
    /// </summary>
    public static void GrowWindow(IntPtr lParam, int height, int amount, int anchorTop)
    {
        WINDOWPOS position = Marshal.PtrToStructure<WINDOWPOS>(lParam);
        if ((position.flags & SWP_NOSIZE) != 0 || position.cy != height)
        {
            return;
        }

        position.cy += amount;
        if ((position.flags & SWP_NOMOVE) == 0 && position.y < anchorTop)
        {
            position.y -= amount;
        }

        Marshal.StructureToPtr(position, lParam, false);
    }

    public static Size GetWindowSize(IntPtr handle)
    {
        return GetWindowRect(handle, out RECT bounds)
            ? new Size(bounds.right - bounds.left, bounds.bottom - bounds.top)
            : Size.Empty;
    }

    /// <summary>Dibuja sobre toda la ventana, incluido el marco.</summary>
    public static void PaintFrame(IntPtr handle, Action<Graphics, Size> paint)
    {
        IntPtr hdc = GetWindowDC(handle);
        if (hdc == IntPtr.Zero)
        {
            return;
        }

        try
        {
            using Graphics graphics = Graphics.FromHdc(hdc);
            paint(graphics, GetWindowSize(handle));
        }
        finally
        {
            _ = ReleaseDC(handle, hdc);
        }
    }

    public static void HideHorizontalScrollBar(IntPtr handle)
    {
        int style = GetWindowLong(handle, GWL_STYLE);
        if ((style & WS_HSCROLL) != 0)
        {
            _ = SetWindowLong(handle, GWL_STYLE, style & ~WS_HSCROLL);
        }
    }

    /// <summary>Altura de la cabecera de una lista en columnas, que Windows Forms no expone.</summary>
    public static int GetHeaderHeight(ListView list)
    {
        IntPtr header = SendMessage(list.Handle, LVM_GETHEADER, 0, 0);
        return header != 0 && GetWindowRect(header, out RECT bounds) ? bounds.bottom - bounds.top : 0;
    }

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static partial int GetWindowLong(IntPtr hwnd, int index);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static partial int SetWindowLong(IntPtr hwnd, int index, int value);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    private static partial IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(IntPtr hwnd, out RECT bounds);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

    [LibraryImport("user32.dll")]
    private static partial IntPtr GetWindowDC(IntPtr hwnd);

    [LibraryImport("user32.dll")]
    private static partial int ReleaseDC(IntPtr hwnd, IntPtr hdc);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(IntPtr hwnd, uint attribute, ref int value, int size);

    [LibraryImport("uxtheme.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int SetWindowTheme(IntPtr hwnd, string appName, string idList);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetComboBoxInfo(IntPtr hwnd, ref COMBOBOXINFO info);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool FlashWindowEx(ref FLASHWINFO pwfi);

    [StructLayout(LayoutKind.Sequential)]
    private struct FLASHWINFO
    {
        public uint cbSize;
        public IntPtr hwnd;
        public uint dwFlags;
        public uint uCount;
        public uint dwTimeout;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int left;
        public int top;
        public int right;
        public int bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WINDOWPOS
    {
        public IntPtr hwnd;
        public IntPtr hwndInsertAfter;
        public int x;
        public int y;
        public int cx;
        public int cy;
        public uint flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct COMBOBOXINFO
    {
        public uint cbSize;
        public RECT rcItem;
        public RECT rcButton;
        public uint stateButton;
        public IntPtr hwndCombo;
        public IntPtr hwndItem;
        public IntPtr hwndList;
    }
}
