using System.IO;
using MediaGrab.Infrastructure;
using MediaGrab.Models;

namespace MediaGrab.Services;

/// <summary>
/// Comprueba si ffmpeg está disponible para yt-dlp: en el PATH o junto al propio yt-dlp.
/// </summary>
internal static class FfmpegLocator
{
    private const string ExecutableName = "ffmpeg.exe";

    public static bool IsAvailable(YtDlpCommand command)
    {
        if (ToolPaths.Find(ExecutableName) != null)
        {
            return true;
        }

        // yt-dlp también lo busca en su propia carpeta.
        string ytDlp = Path.IsPathRooted(command.Executable) ? command.Executable : ToolPaths.Find(command.Executable + ".exe");
        string folder = ytDlp != null && !command.IsPythonModule ? Path.GetDirectoryName(ytDlp) : null;

        return folder != null && File.Exists(Path.Combine(folder, ExecutableName));
    }
}
