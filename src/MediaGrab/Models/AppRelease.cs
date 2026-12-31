using System;
using System.Collections.Generic;

namespace MediaGrab.Models;

/// <summary>Versión de MediaGrab publicada en GitHub.</summary>
internal sealed record AppRelease(Version Version, IReadOnlyList<ReleaseAsset> Assets);

/// <summary>Archivo de una release. Sha256 está en hexadecimal, o es null si GitHub no lo indica.</summary>
internal sealed record ReleaseAsset(string Name, string Url, string Sha256);
