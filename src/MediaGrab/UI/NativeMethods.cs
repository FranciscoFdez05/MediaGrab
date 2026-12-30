using System;
using System.Runtime.CompilerServices;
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

    /// <summary>Cambia la barra de título entre clara y oscura. Las versiones de Windows sin soporte lo ignoran.</summary>
    public static void SetDarkTitleBar(Form form, bool dark)
    {
        int value = dark ? 1 : 0;
        _ = DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int));
    }

    /// <summary>Vuelve a crear la ventana nativa de un control y las de sus hijos (WinForms solo lo permite desde el propio control).</summary>
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "RecreateHandle")]
    public static extern void RecreateHandle(Control control);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(IntPtr hwnd, uint attribute, ref int value, int size);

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
}
