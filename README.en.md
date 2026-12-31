<p align="center">
	<a href="README.md"><img src="https://img.shields.io/badge/Espa%C3%B1ol-30363D?style=for-the-badge" alt="Leer en español" /></a>
	<a href="README.en.md"><img src="https://img.shields.io/badge/English-238636?style=for-the-badge" alt="English (current language)" /></a>
</p>

<p align="center">
	<img src="docs/images/logo.png" alt="MediaGrab logo" width="140" />
</p>

<h1 align="center">MediaGrab</h1>

<p align="center">
	<a href="https://github.com/FranciscoFdez05/MediaGrab/releases/latest"><img src="https://img.shields.io/badge/version-1.4.0-3DDC97" alt="Version 1.4.0" /></a>
	<a href="https://github.com/FranciscoFdez05/MediaGrab/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/FranciscoFdez05/MediaGrab/ci.yml?branch=master&label=CI&logo=github" alt="CI status" /></a>
	<a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-blue" alt="MIT license" /></a>
</p>

<p align="center">
	<img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4" alt="Windows 10 and 11" />
	<img src="https://img.shields.io/badge/architecture-x64%20%7C%20x86%20%7C%20ARM64-6E7681" alt="x64, x86 and ARM64 architectures" />
	<img src="https://img.shields.io/badge/C%23-14-512BD4" alt="C# 14" />
	<img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10" />
</p>

MediaGrab is a Windows desktop app that downloads video (MP4) or audio (MP3) from any link supported by [yt-dlp](https://github.com/yt-dlp/yt-dlp): YouTube, Vimeo, Twitch, social networks, direct file links and [many other sites](https://github.com/yt-dlp/yt-dlp/blob/master/supportedsites.md). It is for anyone who wants to use yt-dlp without typing commands: paste the link, choose a folder, format and quality, and download.

> [!NOTE]
> MediaGrab is an independent project. It is not an official product of yt-dlp, FFmpeg, YouTube or any of the other sites mentioned, nor is it endorsed by them.

<p align="center">
	<img src="assets/preview.png" alt="MediaGrab main window" width="840" />
</p>

## ✨ Features ✨

- MP4 video or MP3 audio at the quality you choose: up to 4K for video and 128 to 320 kbps for audio.
- Download queue: add several links at once and cancel, retry or remove each one.
- Playlists, added to the queue one video at a time.
- Preview with thumbnail, title, author, duration and the qualities the video offers.
- Clip downloads, by setting a start and end time.
- Subtitles, metadata and cover art.
- Maximum compatibility mode (H.264 and AAC) for TVs and older players.
- Browser cookies for private or age-restricted videos.
- History, to open or repeat previous downloads.
- Links are filled in automatically when you copy one and return to the app; you can also paste them or drag them from the browser.
- Progress with speed and time remaining, also shown on the taskbar icon.
- Opens the folder with the finished file already selected.
- Remembers the folder, format, quality and options between sessions.
- Installs yt-dlp and ffmpeg if they are missing, and updates yt-dlp from within the app.
- Tells you when a new version of MediaGrab is available and installs it if you accept.
- Light and dark themes.
- Stays sharp on scaled displays and when moved between monitors.

## 🖥 Requirements

**To use it**

| Requirement | Details |
|---|---|
| System | Windows 10 (1809 or later) or 11, 64-bit, 32-bit or ARM |
| [yt-dlp](https://github.com/yt-dlp/yt-dlp) | The app offers to install it if it cannot find it |
| [ffmpeg](https://ffmpeg.org/) | Merges video and audio and creates MP3s. The app offers to install it too |

**To build it**

| Requirement | Details |
|---|---|
| [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | It must be a 10.0.x version: with only a later SDK installed, `global.json` prevents the build |
| [Inno Setup 6](https://jrsoftware.org/isdl.php) | Only to generate the release files |
| Visual Studio 2026 | Optional, to edit the interface with the designer |

## 📦 Installation guide ⚙

### Download MediaGrab

1. Open the [latest release](https://github.com/FranciscoFdez05/MediaGrab/releases/latest) and download the file with this ending, depending on your computer:

   | Computer | Installer | Portable |
   |---|---|---|
   | 64-bit (most common) | `x64-setup.exe` | `x64-portable.exe` |
   | 32-bit | `x86-setup.exe` | `x86-portable.exe` |
   | ARM processor | `arm64-setup.exe` | `arm64-portable.exe` |

2. Open it. The installer adds a Start menu shortcut and does not ask for administrator permissions; the portable version runs directly, with nothing to install. Both include .NET.
3. If Windows SmartScreen shows a warning, click *More info* → *Run anyway*. It appears because the executable is not signed.
4. If yt-dlp or ffmpeg is missing, accept when the app offers to install it.

`SHA256SUMS` contains the hashes to verify your download:

```powershell
Get-FileHash .\MediaGrab-1.4.0-win-x64-setup.exe -Algorithm SHA256
```

When there is a new version, click `Actualizar` (Update) in the notice or use `Ayuda > Buscar actualizaciones` (Help > Check for updates). Versions 1.3.0 and earlier are updated by hand: install the new version over the old one or replace the portable file. Either way, your preferences and history are kept. They are also kept when you uninstall; if you do not want them, delete `%APPDATA%\MediaGrab`.

### Install yt-dlp and ffmpeg manually

The yt-dlp winget package also installs ffmpeg and Deno, which yt-dlp recommends for YouTube:

```powershell
winget install --id yt-dlp.yt-dlp --exact
```

### Build from source

```powershell
git clone https://github.com/FranciscoFdez05/MediaGrab.git
cd MediaGrab
dotnet run --project src/MediaGrab
```

To generate the release installers and portable files in `dist/`:

```powershell
.\build.ps1
```

## 📋 User guide 🕹

### Getting started

The interface is in Spanish, so buttons and menus are named here as they appear in the app.

1. Copy a link and return to MediaGrab: it is filled in automatically. You can also use `Pegar` (Paste), which accepts several links at once, or drag the link onto the window.
2. If you like, click `Ver vista previa` (Show preview). It appears on its own when you paste or drag a single link, and `Calidad` (Quality) then lists only what that video offers.
3. Choose the folder in `Guardar en` (Save to).
4. Select `Vídeo (MP4)` or `Audio (MP3)` and the `Calidad`.
5. Click `Descargar` (Download) or press Enter. The download joins the queue and you can keep adding more.
6. Double-click a finished download to see it in its folder or, if it failed, to see why.

If the link is a YouTube video inside a playlist, the app asks whether you want the whole playlist or just that video.

### More options

<p align="center">
	<img src="assets/options.png" alt="MediaGrab with the Más opciones panel open" width="840" />
</p>

Open them with `Más opciones` (More options).

| Option | Default | What it does |
|---|---|---|
| `Máxima compatibilidad (H.264)` (Maximum compatibility) | Off | Prefers H.264 and AAC. On some sites this limits the resolution to 1080p |
| `Guardar metadatos y carátula` (Save metadata and cover art) | On | Saves title, author and chapters. Cover art is added to MP3s |
| `Subtítulos` (Subtitles) | `Sin subtítulos` (None) | Embeds them in the MP4 and saves them as `.srt`. Falls back to automatic captions if there are no others |
| `Cookies de` (Cookies from) | `No usar` (Don't use) | Uses the session you are signed in to in that browser |
| `Fragmento desde … hasta` (Clip from … to) | Empty | Downloads only a part, for example from `1:30` to `2:45` |

### Other settings

| Setting | Default | Where to change it |
|---|---|---|
| Folder | Your user's `Downloads` | `Guardar en` |
| Format | `Vídeo (MP4)` | `Formato` (Format) |
| Quality | `La mejor` (Best) | `Calidad`; remembered separately for video and audio |
| Theme | Dark | Sun or moon button, on the right of the menu bar |
| Check for updates | On, at most once a day | `Ayuda > Buscar actualizaciones al iniciar` (Help > Check for updates on startup) |

Preferences and history are stored only on your computer, in `%APPDATA%\MediaGrab`.

### Shortcuts

| Key | Action |
|---|---|
| Enter | Download |
| `Esc` | Cancel the current download |
| `Ctrl+E` | Open the downloads folder |
| `Ctrl+H` | Open the history |
| `Del` | Remove the selection from the queue |

### Limitations

- The interface is only available in Spanish.
- Downloads run one at a time, in order.
- The queue is not kept when you close the app; the history is.
- Subtitles are not available for MP3s or clips.
- If MediaGrab is in a protected folder or was installed with winget, the new version notice only opens the download page.

### Common problems

| Problem | Solution |
|---|---|
| A site starts failing, for example with *HTTP Error 403* | `Herramientas > Actualizar yt-dlp` (Tools > Update yt-dlp) |
| The site asks you to sign in | Sign in with your browser and select it in `Más opciones > Cookies de` |
| Chrome or Edge cookies cannot be read | Windows usually blocks them: use Firefox |
| `Falta ffmpeg · Instalar` (ffmpeg missing · Install) appears at the bottom right | Click it to install ffmpeg |
| `Actualizar yt-dlp` is disabled | Wait for the queue to finish |

### Documentation

- [Full documentation](DOCUMENTATION.en.md)
- [Changelog](CHANGELOG.md)

## 🤝 Contributing 🤝

1. Fork the repository and create a branch: `git checkout -b my-change`.
2. Make your changes and check that the tests pass:

   ```powershell
   dotnet test
   ```

3. Push the branch and open a pull request. CI runs the tests and the build again.

### Publishing a version

1. Change `<Version>` in `src/MediaGrab/MediaGrab.csproj` and add its section to [CHANGELOG.md](CHANGELOG.md).
2. Push a tag with the same number, preceded by `v`:

   ```powershell
   git tag v1.4.0
   git push origin v1.4.0
   ```

GitHub Actions runs the tests, builds the app and creates a draft release, which you must review and publish. The details, including winget, are in the [documentation](DOCUMENTATION.en.md#publishing).

## 📜 License

MediaGrab is distributed under the [MIT](LICENSE) license.

yt-dlp and ffmpeg are independent projects with their own licenses. MediaGrab does not bundle them: it uses the ones installed on your computer. The licenses for .NET, which is bundled, are in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) and in `Ayuda > Licencias` (Help > Licenses).

Only download content you have the right to download, and respect each site's terms of use.

---

<p align="center">Developed with ❤ by <a href="https://github.com/FranciscoFdez05">Francisco</a></p>
