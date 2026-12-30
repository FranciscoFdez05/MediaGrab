<#
.SYNOPSIS
    Ejecuta los tests, compila MediaGrab y prepara en dist/ los archivos para GitHub Releases.

.DESCRIPTION
    Genera en dist/, para x64, x86 y ARM64:
      MediaGrab-X.Y.Z-win-ARQ-setup.exe      Instalador.
      MediaGrab-X.Y.Z-win-ARQ-portable.exe   Un único .exe que funciona sin instalar nada.
      SHA256SUMS                             Hashes para verificar las descargas.
      RELEASE_NOTES.md                       Descripción de la release (de CHANGELOG.md).
      winget\                                Manifiestos para publicar la versión en winget.

    Requiere el SDK de .NET 10 (https://dotnet.microsoft.com/download) e Inno Setup 6
    (https://jrsoftware.org/isdl.php).

.PARAMETER Tag
    Etiqueta de Git con la que se publica la release. Debe ser "v" y la versión del proyecto,
    que es también el valor por defecto.

.PARAMETER InnoSetup
    Ruta de ISCC.exe, si no está en el PATH ni en su carpeta de instalación habitual.

.EXAMPLE
    .\build.ps1

.EXAMPLE
    .\build.ps1 -SkipTests
#>
[CmdletBinding()]
param(
    [switch]$SkipTests,
    [string]$Tag,
    [string]$InnoSetup
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$project = Join-Path $root 'src\MediaGrab\MediaGrab.csproj'
$solution = Join-Path $root 'MediaGrab.slnx'
$dist = Join-Path $root 'dist'
$runtimes = @(
    @{ Name = 'win-x64'; Setup = 'x64compatible'; Winget = 'x64' },
    @{ Name = 'win-x86'; Setup = 'x86compatible'; Winget = 'x86' },
    @{ Name = 'win-arm64'; Setup = 'arm64'; Winget = 'arm64' }
)

function Invoke-DotNet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($args[0]) falló (código $LASTEXITCODE)."
    }
}

# Ejecuta el mismo programa una vez por arquitectura, a la vez, y falla si falla alguna.
function Invoke-Parallel([string]$FilePath, [scriptblock]$GetArguments) {
    $jobs = foreach ($runtime in $runtimes) {
        $log = Join-Path $staging "$($runtime.Name)-$([guid]::NewGuid()).log"
        $process = Start-Process $FilePath -ArgumentList (& $GetArguments $runtime) -PassThru -WindowStyle Hidden `
            -RedirectStandardOutput $log -RedirectStandardError "$log.err"
        $null = $process.Handle # Sin leerlo aquí, ExitCode queda vacío al terminar.
        @{ Name = $runtime.Name; Process = $process; Log = $log }
    }

    $failed = @()
    foreach ($job in $jobs) {
        $job.Process.WaitForExit()
        if ($job.Process.ExitCode -ne 0) {
            Get-Content $job.Log, "$($job.Log).err" | Write-Host
            $failed += $job.Name
        }
    }
    if ($failed) {
        throw "$(Split-Path $FilePath -Leaf) falló para $($failed -join ', ')."
    }
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'No se encontró el SDK de .NET. Instala el SDK de .NET 10: https://dotnet.microsoft.com/download'
}

if (-not $InnoSetup) {
    $InnoSetup = @(
        (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    ) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
}
if (-not $InnoSetup) {
    throw 'No se encontró Inno Setup 6. Instálalo (https://jrsoftware.org/isdl.php) o indica la ruta de ISCC.exe con -InnoSetup.'
}

$version = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $Tag) { $Tag = "v$version" }
if ($Tag -cne "v$version") {
    throw "La etiqueta '$Tag' no coincide con la versión del proyecto (v$version). Cambia <Version> en MediaGrab.csproj o la etiqueta."
}
Write-Host "MediaGrab $version" -ForegroundColor Cyan

# 1. Tests.
if (-not $SkipTests) {
    Write-Host 'Ejecutando los tests...' -ForegroundColor Cyan
    Invoke-DotNet test $solution -c Release --nologo --verbosity quiet
}

# 2. Un .exe con .NET incluido y un instalador por arquitectura.
if (Test-Path $dist) {
    Remove-Item $dist -Recurse -Force
}
New-Item -ItemType Directory -Path $dist | Out-Null

$staging = Join-Path ([IO.Path]::GetTempPath()) ("MediaGrab-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $staging | Out-Null

try {
    Write-Host 'Publicando los portables...' -ForegroundColor Cyan
    # Se restaura una sola vez para todas las arquitecturas, porque comparten project.assets.json.
    # Los argumentos -p: van entre comillas: PowerShell 7 los parte en dos si no.
    Invoke-DotNet restore $project '-p:SelfContained=true' --verbosity quiet
    Invoke-Parallel 'dotnet' {
        param($runtime)
        'publish', "`"$project`"", '-c', 'Release', '--no-restore', '--nologo', '--verbosity', 'quiet',
        "-p:RuntimeIdentifier=$($runtime.Name)", '-p:SelfContained=true', '-p:EnableCompressionInSingleFile=true',
        '-p:DebugType=None', '-p:DebugSymbols=false', '-o', "`"$(Join-Path $staging $runtime.Name)`""
    }
    foreach ($runtime in $runtimes) {
        Copy-Item (Join-Path $staging "$($runtime.Name)\MediaGrab.exe") (Join-Path $dist "MediaGrab-$version-$($runtime.Name)-portable.exe")
    }

    Write-Host 'Creando los instaladores...' -ForegroundColor Cyan
    Invoke-Parallel $InnoSetup {
        param($runtime)
        '/Qp', "/DVersion=$version", "/DArchitecture=$($runtime.Setup)",
        "`"/DSource=$(Join-Path $dist "MediaGrab-$version-$($runtime.Name)-portable.exe")`"",
        "`"/DOutput=$dist`"", "/DOutputName=MediaGrab-$version-$($runtime.Name)-setup",
        "`"$(Join-Path $root 'installer\MediaGrab.iss')`""
    }
}
finally {
    Remove-Item $staging -Recurse -Force -ErrorAction SilentlyContinue
}

# 3. Hashes.
$hashes = Get-ChildItem $dist -File | ForEach-Object {
    '{0}  {1}' -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), $_.Name
}
[IO.File]::WriteAllLines((Join-Path $dist 'SHA256SUMS'), [string[]]$hashes)

# 4. Descripción de la release: la sección de CHANGELOG.md de esta versión y cómo instalarla.
$changelog = Get-Content (Join-Path $root 'CHANGELOG.md') -Encoding UTF8
$start = [array]::FindIndex([string[]]$changelog, [Predicate[string]] { param($line) $line.StartsWith("## [$version]") })
if ($start -lt 0) {
    throw "CHANGELOG.md no tiene una sección para $version."
}
$end = [array]::FindIndex([string[]]$changelog, $start + 1, [Predicate[string]] { param($line) $line -like '## *' })
if ($end -lt 0) { $end = $changelog.Count }
$section = (($changelog[($start + 1)..($end - 1)]) -join "`n").Trim() -split "`n"

$notes = $section + @(
    '',
    '### Instalación',
    '',
    "- **Instalador (recomendado):** ``MediaGrab-$version-win-x64-setup.exe``. Crea el acceso en el menú Inicio y no pide permisos de administrador.",
    "- **Portable:** ``MediaGrab-$version-win-x64-portable.exe``. Se abre directamente, sin instalar nada.",
    '- En Windows de 32 bits, elige los archivos `win-x86`; en equipos con procesador ARM, los `win-arm64`.',
    '- MediaGrab necesita [yt-dlp](https://github.com/yt-dlp/yt-dlp) y [ffmpeg](https://ffmpeg.org/). Si faltan, la app ofrece instalarlos.',
    '- Los `.exe` no llevan firma digital, así que Windows SmartScreen puede mostrar una advertencia. Puedes comprobar la descarga con `SHA256SUMS`.'
)
[IO.File]::WriteAllLines((Join-Path $dist 'RELEASE_NOTES.md'), [string[]]$notes, (New-Object System.Text.UTF8Encoding($false)))

# 5. Manifiestos de winget. Los hashes son los de estos mismos .exe: hay que enviar los generados junto a la release publicada.
$packageId = 'FranciscoFdez05.MediaGrab'
$repository = 'https://github.com/FranciscoFdez05/MediaGrab'
$installers = foreach ($runtime in $runtimes) {
    $file = "MediaGrab-$version-$($runtime.Name)-portable.exe"
    "- Architecture: $($runtime.Winget)"
    "  InstallerUrl: $repository/releases/download/$Tag/$file"
    "  InstallerSha256: $((Get-FileHash (Join-Path $dist $file) -Algorithm SHA256).Hash)"
}
$schema = '1.10.0'

$manifests = @{
    "$packageId.yaml" = @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.version.$schema.schema.json
PackageIdentifier: $packageId
PackageVersion: $version
DefaultLocale: es-ES
ManifestType: version
ManifestVersion: $schema
"@
    "$packageId.installer.yaml" = @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.installer.$schema.schema.json
PackageIdentifier: $packageId
PackageVersion: $version
MinimumOSVersion: 10.0.17763.0
InstallerType: portable
Commands:
- mediagrab
Dependencies:
  PackageDependencies:
  - PackageIdentifier: yt-dlp.yt-dlp
Installers:
$($installers -join "`n")
ManifestType: installer
ManifestVersion: $schema
"@
    "$packageId.locale.es-ES.yaml" = @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.defaultLocale.$schema.schema.json
PackageIdentifier: $packageId
PackageVersion: $version
PackageLocale: es-ES
Publisher: FranciscoFdez05
PublisherUrl: https://github.com/FranciscoFdez05
PackageName: MediaGrab
PackageUrl: $repository
License: MIT
LicenseUrl: $repository/blob/master/LICENSE
ShortDescription: Descarga vídeo (MP4) y audio (MP3) desde cualquier URL compatible con yt-dlp.
Tags:
- downloader
- mp3
- mp4
- video
- yt-dlp
ReleaseNotesUrl: $repository/releases/tag/$Tag
ManifestType: defaultLocale
ManifestVersion: $schema
"@
}

$wingetFolder = Join-Path $dist 'winget'
New-Item -ItemType Directory -Path $wingetFolder | Out-Null
foreach ($name in $manifests.Keys) {
    [IO.File]::WriteAllText((Join-Path $wingetFolder $name), $manifests[$name] + "`n", (New-Object System.Text.UTF8Encoding($false)))
}

Write-Host ''
Write-Host "MediaGrab $version listo en $dist" -ForegroundColor Green
Get-ChildItem $dist -File | ForEach-Object { '  {0,-45} {1,10:N1} MB' -f $_.Name, ($_.Length / 1MB) }
