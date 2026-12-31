using System;
using System.Threading;
using System.Windows.Forms;
using MediaGrab.Services;
using MediaGrab.UI;

namespace MediaGrab;

internal static class Program
{
    /// <summary>
    /// Punto de entrada principal para la aplicación.
    /// </summary>
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += OnThreadException;

        // Escalado por monitor, estilos visuales y renderizado de texto (ver MediaGrab.csproj).
        ApplicationConfiguration.Initialize();

        if (AppUpdater.TryApply(args, ConfirmUpdateRetry))
        {
            return;
        }

        Application.Run(new MainForm());
    }

    private static bool ConfirmUpdateRetry(string error)
    {
        return MessageBox.Show(
            $"No se pudo sustituir la versión anterior de MediaGrab. Cierra las demás ventanas de MediaGrab y vuelve a intentarlo.\n\n{error}",
            "Actualizar MediaGrab",
            MessageBoxButtons.RetryCancel,
            MessageBoxIcon.Warning) == DialogResult.Retry;
    }

    private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
    {
        // Último recurso: informar del error sin cerrar la aplicación de golpe.
        MessageBox.Show(
            $"Se ha producido un error inesperado:\n\n{e.Exception.Message}",
            "MediaGrab",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
