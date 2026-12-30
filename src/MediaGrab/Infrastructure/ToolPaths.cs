using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MediaGrab.Infrastructure;

/// <summary>
/// Carpetas donde buscar programas externos. El PATH de un proceso no cambia mientras está abierto,
/// así que se añade el actual del registro: lo recién instalado se encuentra sin reiniciar la app.
/// </summary>
internal static class ToolPaths
{
    /// <summary>PATH de este proceso ampliado con el del registro y los accesos de winget.</summary>
    public static string SearchPath()
    {
        string wingetLinks = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet", "Links");

        IEnumerable<string> folders = new[]
        {
            Environment.GetEnvironmentVariable("PATH"),
            Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User),
            Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Machine),
            wingetLinks
        }
        .SelectMany(path => (path ?? string.Empty).Split(Path.PathSeparator))
        .Select(folder => folder.Trim())
        .Where(folder => folder.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase);

        return string.Join(Path.PathSeparator, folders);
    }

    /// <summary>Ruta completa del ejecutable, o null si no está en ninguna carpeta de búsqueda.</summary>
    public static string Find(string executableName)
    {
        return SearchPath()
            .Split(Path.PathSeparator)
            .Select(folder => Path.Combine(folder.Trim('"'), executableName))
            .FirstOrDefault(File.Exists);
    }
}
