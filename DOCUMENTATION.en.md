# MediaGrab documentation

[Leer en español](DOCUMENTACION.md) · [Back to the README](README.en.md)

Technical details of MediaGrab 1.4.0. To install and use it, the [README](README.en.md) is all you need.

- [Architecture](#architecture)
- [Folder structure](#folder-structure)
- [How it works](#how-it-works)
- [Configuration](#configuration)
- [Data formats](#data-formats)
- [Network connections](#network-connections)
- [Building](#building)
- [Tests](#tests)
- [Publishing](#publishing)

## Architecture

MediaGrab is a Windows Forms app on .NET 10, with no NuGet packages in the main project. It does not download videos itself: it runs yt-dlp as an external process, interprets its output and displays it. yt-dlp in turn uses ffmpeg to merge, convert and trim.

| Layer | Responsibility |
|---|---|
| `UI` | Windows and panels. Validates input and shows status |
| `Services` | Queue, downloads, media information, history, installation and updates |
| `Infrastructure` | External processes, paths, links and preferences |
| `Models` | Data types shared by the other layers |

The path of a download:

1. `MainForm` validates the link, folder and options, and creates a `DownloadRequest`.
2. It checks that yt-dlp and ffmpeg are available and offers to install whatever is missing.
3. It adds the request to `DownloadQueue`; for a playlist, one request per video.
4. The queue calls `YtDlpDownloader`, which runs yt-dlp through `ProcessRunner`.
5. `DownloadProgressTracker` turns each output line into a percentage and a text.
6. When it finishes, the download is saved in `DownloadHistory`.

## Folder structure

```text
MediaGrab/
├── src/MediaGrab/
│   ├── Program.cs                      Entry point and global error handling
│   ├── UI/
│   │   ├── MainForm.cs                 Main window
│   │   ├── PreviewPanel.cs             Link preview
│   │   ├── AdvancedOptionsPanel.cs     Más opciones panel
│   │   ├── QueuePanel.cs               Queue list and its actions
│   │   ├── HistoryForm.cs              History window
│   │   ├── LicensesForm.cs             Licenses window
│   │   ├── ThumbnailLoader.cs          Thumbnail download
│   │   ├── Theme.cs                    Colors of the light and dark themes
│   │   ├── ThemedControls.cs           Cards, buttons, fields and lists using the theme colors
│   │   ├── MenuRenderer.cs             Drawing of the menus and the status bar
│   │   ├── TaskbarProgress.cs          Taskbar progress
│   │   └── NativeMethods.cs            Windows functions, such as flashing the window
│   ├── Services/
│   │   ├── DownloadQueue.cs            Queue: order, cancellation and retries
│   │   ├── YtDlpDownloader.cs          yt-dlp arguments, download and error summary
│   │   ├── DownloadProgressTracker.cs  yt-dlp output turned into progress
│   │   ├── MediaInfoReader.cs          Title, qualities and playlists without downloading
│   │   ├── DownloadHistory.cs          History
│   │   ├── YtDlpLocator.cs             Finds yt-dlp
│   │   ├── FfmpegLocator.cs            Finds ffmpeg
│   │   ├── YtDlpInstaller.cs           Installation and updates
│   │   ├── UpdateChecker.cs            Finds new MediaGrab versions
│   │   └── AppUpdater.cs               Downloads and installs the new version
│   ├── Infrastructure/
│   │   ├── ProcessRunner.cs            External processes with cancellation
│   │   ├── ToolPaths.cs                Folders to search for programs
│   │   ├── WebLinks.cs                 Link and playlist detection
│   │   └── AppSettings.cs              Preferences
│   ├── Models/                         Request, quality, clip, history and results
│   ├── Assets/app.ico                  Icon
│   ├── app.manifest                    Windows compatibility and permissions
│   └── MediaGrab.csproj                Version, metadata and publishing
├── installer/MediaGrab.iss             Windows installer
├── tests/MediaGrab.Tests/              xUnit tests
├── assets/                             README screenshots
├── docs/images/                        Logo
├── tools/make_logo.py                  Logo and icon generator
├── .github/workflows/ci.yml            Tests, build and publishing
├── build.ps1                           Tests and release files
├── global.json                         .NET SDK version
├── THIRD-PARTY-NOTICES.txt             Licenses of what the executable bundles
└── MediaGrab.slnx                      Solution
```

## How it works

### Links

- `http` and `https` links are accepted. When you paste or drag text, every link in it is extracted, without duplicates.
- When you return to the window with a copied link and the field is empty, it is filled in automatically. In that case, the preview is not requested until the user clicks `Ver vista previa` (Show preview).
- If the link is a YouTube video inside a playlist, the app asks whether you want the whole playlist. It does not ask for automatic mixes (`list=RD...`), which never end.

### Preview and playlists

`MediaInfoReader` runs yt-dlp with `--dump-single-json --flat-playlist` and reads the title, author, duration, thumbnail and resolutions. Those resolutions fill the `Calidad` (Quality) list, and the closest one that does not exceed the preferred quality is selected.

For a playlist, it gets the videos, which are added to the queue one by one. With more than 25, the app asks for confirmation. If the videos have no link of their own, the whole playlist is downloaded as a single item.

### Queue

It downloads items one at a time, in order, and a failure does not stop the ones that follow.

| State | Available actions |
|---|---|
| `En espera` (Waiting) | Cancel, remove |
| In progress | Cancel |
| `Completada` (Completed) | Show in folder, remove |
| `Error` | View details, retry, remove |
| `Cancelada` (Canceled) | Retry, remove |

`Limpiar terminadas` (Clear finished) removes only completed items. Canceling a download ends yt-dlp and its child processes. If you close the app while downloads are running, it asks for confirmation and the window waits for those processes to end.

### yt-dlp arguments

| App option | Arguments |
|---|---|
| Always | `--newline`, `--encoding utf-8`, `--no-playlist` (or `--yes-playlist`), `--print-to-file`, `--output` |
| MP4, best | `--format bestvideo+bestaudio/best --merge-output-format mp4` |
| MP4, with a limit | The same format, with `[height<=N]` |
| MP3 | `--extract-audio --audio-format mp3 --audio-quality 0`, or `NK` for a fixed bitrate |
| Maximum compatibility | `--format-sort vcodec:h264,lang,quality,res,fps,hdr:12,acodec:aac` |
| Metadata and cover art | `--embed-metadata`; for MP3, also `--embed-thumbnail --convert-thumbnails jpg` |
| Subtitles | `--write-subs --write-auto-subs --sub-langs ... --convert-subs srt --embed-subs --ignore-errors` |
| Clip | `--download-sections "*start-end"`; for MP4, also `--force-keyframes-at-cuts` |
| Cookies | `--cookies-from-browser BROWSER` |

### File names

The name is `Title [ID]`, with the title limited to 150 bytes, plus whatever sets that download apart:

| Download | Example |
|---|---|
| MP4 | `Title [aqz-KE-bpKQ] 1080p.mp4` |
| Compatible MP4 | `Title [aqz-KE-bpKQ] 1080p (compatible).mp4` |
| MP3, best | `Title [aqz-KE-bpKQ].mp3` |
| MP3 at 192 kbps | `Title [aqz-KE-bpKQ] 192kbps.mp3` |
| Clip | `Title [aqz-KE-bpKQ] 1080p (1m30s-2m45s).mp4` |

This way, two versions of the same video are not mixed up or treated as already downloaded.

### Progress

An MP4 usually downloads video and audio separately. `DownloadProgressTracker` splits the percentage between the files yt-dlp announces and, for a playlist downloaded as a whole, between its videos. The percentage never goes backwards, and subtitles do not count. For a clip, progress is calculated from the time ffmpeg reports.

### Errors

If yt-dlp fails, its `ERROR:` lines are shown or, if there are none, the last 15 lines. The app adds an explanation when yt-dlp has not been updated for more than 90 days, when the site asks you to sign in, and when Windows prevents cookies from being read.

### Themes

The sun or moon button in the menu bar switches between the light and dark themes without restarting the app. `Theme` keeps one palette per theme and applies it to the open windows; the controls in `ThemedControls.cs` draw themselves with it. With Windows high contrast, the system colors are used.

### yt-dlp and ffmpeg

yt-dlp is searched for in this order:

1. The process `PATH`, the current one in the registry and the winget links folder.
2. The winget and Python (pip) installation folders.
3. The `yt_dlp` module of `python` or `py`.

Because the `PATH` is also read from the registry, newly installed programs are found without restarting the app. ffmpeg is searched for in the same `PATH` folders and next to yt-dlp.

| Operation | Methods, in order |
|---|---|
| Install yt-dlp | winget (`yt-dlp.yt-dlp`), pip |
| Update yt-dlp | `yt-dlp -U`, winget, pip. If it is a Python module, only pip |
| Install ffmpeg | winget (`yt-dlp.FFmpeg`) |

## Configuration

Preferences are stored in `%APPDATA%\MediaGrab\settings.json`. They are saved when you add downloads to the queue and when you close the app. If the file does not exist or is damaged, the defaults are used.

| Key | Default | Values |
|---|---|---|
| `DownloadFolder` | `null` | Path. With `null`, the user's `Downloads` is used |
| `DownloadFormat` | `"Mp4"` | `"Mp4"` or `"Mp3"` |
| `VideoQuality` | `0` | Maximum height in pixels; `0` is the best |
| `AudioQuality` | `0` | Bitrate in kbps; `0` is the best |
| `PreferCompatible` | `false` | `true` or `false` |
| `EmbedMetadata` | `true` | `true` or `false` |
| `SubtitleLanguages` | `""` | Codes of the languages the app offers; empty for no subtitles |
| `CookiesBrowser` | `""` | `firefox`, `edge`, `chrome`, `brave`, `opera`, `vivaldi` or empty |
| `ShowAdvancedOptions` | `false` | Whether `Más opciones` (More options) is open |
| `DarkMode` | `true` | `false` for the light theme |
| `CheckUpdatesOnStartup` | `true` | `true` or `false` |
| `LastUpdateCheck` | `"0001-01-01T00:00:00"` | UTC date of the last automatic check |

Subtitles are available in Spanish, English, Spanish and English, French, German, Italian and Portuguese. A `SubtitleLanguages` or `CookiesBrowser` value that is not in the app's list is ignored.

Clip times can be seconds (`90`), `minutes:seconds` (`1:30`) or `hours:minutes:seconds` (`1:02:03`). They are not saved: they are cleared when the download is added, so the next one is not trimmed by mistake.

## Data formats

The history is stored in `%APPDATA%\MediaGrab\history.json`. It is a list of the 300 most recent downloads, newest first:

```json
[
  {
    "Date": "2026-12-30T17:14:29.5582494+01:00",
    "Title": "Spring - Blender Open Movie",
    "Url": "https://www.youtube.com/watch?v=WhWc3b3KhnY",
    "Format": "Mp3",
    "Quality": 0,
    "FilePath": "D:\\Descargas\\Spring - Blender Open Movie [WhWc3b3KhnY].mp3"
  }
]
```

`Quality` follows the same rules as the preferences. `FilePath` contains the destination folder if the final file is not known.

## Updating MediaGrab

`UpdateChecker` queries the latest release and `AppUpdater` downloads the file matching the architecture and installation type to `%LOCALAPPDATA%\MediaGrab\Updates`. It only runs it if its SHA-256 matches the one published by the GitHub API.

| Copy | How it is recognized | How it is updated |
|---|---|---|
| Installed | Has `unins000.exe` next to it | Runs the new installer with `/SILENT /RELAUNCH=1`, which reopens the app |
| Portable | A single `.exe` in a writable folder | The new portable file is opened with `--apply-update`, waits for the old one to close, replaces it keeping its name and opens it |
| Others: winget, development build or protected folder | Everything else | Opens the release page |

Older versions depend on the names `-win-ARCH-setup.exe` and `-win-ARCH-portable.exe`, and on the arguments `/RELAUNCH=1` and `--apply-update`: they must not change.

## Network connections

| Destination | When |
|---|---|
| The link's site, through yt-dlp | When requesting the preview, reading a playlist or downloading |
| The thumbnail server | When showing the preview |
| GitHub API | On startup, at most once a day, and with `Ayuda > Buscar actualizaciones` (Help > Check for updates) |
| GitHub downloads | When you accept a MediaGrab update |
| winget, pip or the yt-dlp server | When installing or updating yt-dlp or ffmpeg |

The startup check can be turned off in `Ayuda > Buscar actualizaciones al iniciar` (Help > Check for updates on startup). MediaGrab does not send your history or preferences.

## Building

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). `global.json` asks for version 10.0.100 or a later one in the 10.0 line; a .NET 11 SDK on its own will not work.

```powershell
dotnet build
dotnet run --project src/MediaGrab
```

Warnings are treated as errors. To edit the interface with the designer, use Visual Studio 2026 or later.

### Release files

```powershell
.\build.ps1
```

It also needs [Inno Setup 6](https://jrsoftware.org/isdl.php). It runs the tests and, if they pass, empties `dist/` and generates, for `x64`, `x86` and `arm64`:

| File | Contents |
|---|---|
| `MediaGrab-X.Y.Z-win-ARCH-setup.exe` | Installer |
| `MediaGrab-X.Y.Z-win-ARCH-portable.exe` | Single executable with .NET included |
| `SHA256SUMS` | Hashes of the installers and portable files |
| `RELEASE_NOTES.md` | Release description, taken from `CHANGELOG.md` |
| `winget\` | Manifests for submitting the version to winget |

| Parameter | Effect |
|---|---|
| `-SkipTests` | Skips the tests |
| `-Tag` | Release tag. It must be `v` plus the project version |
| `-InnoSetup` | Path to `ISCC.exe`, if it is not found automatically |

The installer copies the portable file to `%LOCALAPPDATA%\Programs\MediaGrab`, for the current user only. It recognizes previous installations by their `AppId`, which must not change. Uninstalling does not delete preferences or history.

`THIRD-PARTY-NOTICES.txt` contains the .NET and Windows Forms notices. Review it when changing the .NET version.

### Logo and icon

`tools/make_logo.py` generates `logo.png`, `app.ico` and a review image in the given folder, which must exist. It needs Python and Pillow:

```powershell
pip install pillow
mkdir logo
python tools/make_logo.py logo
```

Then copy `logo.png` to `docs/images/` and `app.ico` to `src/MediaGrab/Assets/`.

## Tests

```powershell
dotnet test
```

The tests use xUnit, need no connection, yt-dlp or ffmpeg, and cover:

| File | What it checks |
|---|---|
| `AppUpdaterTests.cs` | The right file for each installation, hash and replacement |
| `DownloadProgressTrackerTests.cs` | Progress, playlists, clips and subtitles |
| `DownloadQueueTests.cs` | Order, cancellation, retries and failures |
| `InputTests.cs` | Links, clips, new versions and history |
| `LicensesFormTests.cs` | That the licenses are bundled in the executable |
| `MediaInfoReaderTests.cs` | Video and playlist information, and quality selection |
| `ProcessRunnerTests.cs` | Output, exit code and process cancellation |
| `YtDlpDownloaderTests.cs` | Arguments, file names and error messages |

The interface has no automated tests.

## Publishing

1. Change `<Version>` in `src/MediaGrab/MediaGrab.csproj`.
2. Add a section with that number to `CHANGELOG.md`. Without it, `build.ps1` fails.
3. Update the version badge in `README.md` and `README.en.md`.
4. Push a tag with the same number, preceded by `v`:

   ```powershell
   git tag v1.4.0
   git push origin v1.4.0
   ```

5. Review the draft that GitHub Actions creates and publish it.

The `ci.yml` workflow runs on every change to `master` or `main`, on every pull request and on every version tag. It runs `build.ps1` and saves `dist/` as the `MediaGrab` artifact. For a tag, it also creates a draft release with the installers, the portable files, `SHA256SUMS` and the description.

### winget

The manifests contain the hashes of the portable files, so you must submit the ones from the same run that published the release:

1. Download the `MediaGrab` artifact from that GitHub Actions run.
2. Submit its `winget` folder with [wingetcreate](https://github.com/microsoft/winget-create):

   ```powershell
   wingetcreate submit winget
   ```
