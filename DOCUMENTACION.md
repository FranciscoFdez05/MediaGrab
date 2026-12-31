# Documentación de MediaGrab

[Read in English](DOCUMENTATION.en.md) · [Volver al README](README.md)

Detalles técnicos de MediaGrab 1.4.0. Para instalarlo y usarlo basta con el [README](README.md).

- [Arquitectura](#arquitectura)
- [Estructura de carpetas](#estructura-de-carpetas)
- [Cómo funciona](#cómo-funciona)
- [Configuración](#configuración)
- [Formatos de datos](#formatos-de-datos)
- [Conexiones de red](#conexiones-de-red)
- [Compilación](#compilación)
- [Pruebas](#pruebas)
- [Publicación](#publicación)

## Arquitectura

MediaGrab es una aplicación de Windows Forms sobre .NET 10, sin paquetes NuGet en el proyecto principal. No descarga los vídeos por sí misma: ejecuta yt-dlp como proceso externo, interpreta su salida y la muestra. yt-dlp usa a su vez ffmpeg para unir, convertir y recortar.

| Capa | Responsabilidad |
|---|---|
| `UI` | Ventanas y paneles. Valida la entrada y muestra el estado |
| `Services` | Cola, descargas, lectura de información, historial, instalación y actualizaciones |
| `Infrastructure` | Procesos externos, rutas, enlaces y preferencias |
| `Models` | Tipos de datos que comparten las demás capas |

Recorrido de una descarga:

1. `MainForm` valida el enlace, la carpeta y las opciones, y crea un `DownloadRequest`.
2. Comprueba que yt-dlp y ffmpeg están disponibles y, si faltan, ofrece instalarlos.
3. Añade la petición a `DownloadQueue`; si es una lista, una petición por vídeo.
4. La cola llama a `YtDlpDownloader`, que ejecuta yt-dlp con `ProcessRunner`.
5. `DownloadProgressTracker` convierte cada línea de salida en un porcentaje y un texto.
6. Al terminar, la descarga se guarda en `DownloadHistory`.

## Estructura de carpetas

```text
MediaGrab/
├── src/MediaGrab/
│   ├── Program.cs                      Punto de entrada y manejo global de errores
│   ├── UI/
│   │   ├── MainForm.cs                 Ventana principal
│   │   ├── PreviewPanel.cs             Vista previa del enlace
│   │   ├── AdvancedOptionsPanel.cs     Panel Más opciones
│   │   ├── QueuePanel.cs               Lista de la cola y sus acciones
│   │   ├── HistoryForm.cs              Ventana del historial
│   │   ├── LicensesForm.cs             Ventana de licencias
│   │   ├── ThumbnailLoader.cs          Descarga de la miniatura
│   │   ├── Theme.cs                    Colores de los temas claro y oscuro
│   │   ├── ThemedControls.cs           Tarjetas, botones, campos y listas con los colores del tema
│   │   ├── MenuRenderer.cs             Dibujo de los menús y de la barra de estado
│   │   ├── TaskbarProgress.cs          Progreso en la barra de tareas
│   │   └── NativeMethods.cs            Funciones de Windows, como el parpadeo de la ventana
│   ├── Services/
│   │   ├── DownloadQueue.cs            Cola: orden, cancelación y reintentos
│   │   ├── YtDlpDownloader.cs          Argumentos de yt-dlp, descarga y resumen de errores
│   │   ├── DownloadProgressTracker.cs  Salida de yt-dlp convertida en progreso
│   │   ├── MediaInfoReader.cs          Título, calidades y listas sin descargar
│   │   ├── DownloadHistory.cs          Historial
│   │   ├── YtDlpLocator.cs             Búsqueda de yt-dlp
│   │   ├── FfmpegLocator.cs            Búsqueda de ffmpeg
│   │   ├── YtDlpInstaller.cs           Instalación y actualización
│   │   ├── UpdateChecker.cs            Búsqueda de versiones nuevas de MediaGrab
│   │   └── AppUpdater.cs               Descarga e instalación de la versión nueva
│   ├── Infrastructure/
│   │   ├── ProcessRunner.cs            Procesos externos con cancelación
│   │   ├── ToolPaths.cs                Carpetas donde buscar programas
│   │   ├── WebLinks.cs                 Reconocimiento de enlaces y listas
│   │   └── AppSettings.cs              Preferencias
│   ├── Models/                         Petición, calidad, fragmento, historial y resultados
│   ├── Assets/app.ico                  Icono
│   ├── app.manifest                    Compatibilidad y permisos de Windows
│   └── MediaGrab.csproj                Versión, metadatos y publicación
├── installer/MediaGrab.iss             Instalador de Windows
├── tests/MediaGrab.Tests/              Pruebas con xUnit
├── assets/                             Capturas de los README
├── docs/images/                        Logo
├── tools/make_logo.py                  Generador del logo y el icono
├── .github/workflows/ci.yml            Pruebas, compilación y publicación
├── build.ps1                           Pruebas y archivos de la release
├── global.json                         Versión del SDK de .NET
├── THIRD-PARTY-NOTICES.txt             Licencias de lo que incluye el ejecutable
└── MediaGrab.slnx                      Solución
```

## Cómo funciona

### Enlaces

- Se aceptan enlaces `http` y `https`. Al pegar o arrastrar un texto se extraen todos sus enlaces, sin repetir.
- Al volver a la ventana con un enlace copiado y el campo vacío, se rellena solo. En ese caso no se pide la vista previa hasta que el usuario pulsa `Ver vista previa`.
- Si el enlace es de un vídeo de YouTube dentro de una lista, se pregunta si se quiere la lista completa. No se pregunta con las mezclas automáticas (`list=RD...`), que no tienen fin.

### Vista previa y listas

`MediaInfoReader` ejecuta yt-dlp con `--dump-single-json --flat-playlist` y lee el título, el autor, la duración, la miniatura y las resoluciones. Con esas resoluciones se rellena `Calidad`; se elige la más parecida a la preferida sin superarla.

De una lista se obtienen sus vídeos, que se añaden a la cola uno a uno. Con más de 25 se pide confirmación. Si los vídeos no tienen enlace propio, la lista se descarga entera como un solo elemento.

### Cola

Descarga los elementos de uno en uno, en orden, y un fallo no detiene a los siguientes.

| Estado | Acciones posibles |
|---|---|
| En espera | Cancelar, quitar |
| En curso | Cancelar |
| Completada | Mostrar en la carpeta, quitar |
| Error | Ver detalles, reintentar, quitar |
| Cancelada | Reintentar, quitar |

`Limpiar terminadas` quita solo las completadas. Cancelar una descarga termina yt-dlp y sus procesos hijos. Al cerrar la app con descargas en curso se pide confirmación, y la ventana espera a que terminen esos procesos.

### Argumentos de yt-dlp

| Opción de la app | Argumentos |
|---|---|
| Siempre | `--newline`, `--encoding utf-8`, `--no-playlist` (o `--yes-playlist`), `--print-to-file`, `--output` |
| MP4, `La mejor` | `--format bestvideo+bestaudio/best --merge-output-format mp4` |
| MP4, con límite | El mismo formato, con `[height<=N]` |
| MP3 | `--extract-audio --audio-format mp3 --audio-quality 0`, o `NK` con bitrate fijo |
| Máxima compatibilidad | `--format-sort vcodec:h264,lang,quality,res,fps,hdr:12,acodec:aac` |
| Metadatos y carátula | `--embed-metadata`; en MP3, también `--embed-thumbnail --convert-thumbnails jpg` |
| Subtítulos | `--write-subs --write-auto-subs --sub-langs ... --convert-subs srt --embed-subs --ignore-errors` |
| Fragmento | `--download-sections "*inicio-fin"`; en MP4, también `--force-keyframes-at-cuts` |
| Cookies | `--cookies-from-browser NAVEGADOR` |

### Nombre de los archivos

El nombre es `Título [ID]`, con el título limitado a 150 bytes, más lo que distingue a esa descarga:

| Descarga | Ejemplo |
|---|---|
| MP4 | `Título [aqz-KE-bpKQ] 1080p.mp4` |
| MP4 compatible | `Título [aqz-KE-bpKQ] 1080p (compatible).mp4` |
| MP3, la mejor | `Título [aqz-KE-bpKQ].mp3` |
| MP3 a 192 kbps | `Título [aqz-KE-bpKQ] 192kbps.mp3` |
| Fragmento | `Título [aqz-KE-bpKQ] 1080p (1m30s-2m45s).mp4` |

Así, dos versiones del mismo vídeo no se confunden ni se dan por descargadas.

### Progreso

Un MP4 suele bajar el vídeo y el audio por separado. `DownloadProgressTracker` reparte el porcentaje entre los archivos que anuncia yt-dlp y, en una lista descargada entera, entre sus vídeos. El porcentaje nunca retrocede y los subtítulos no cuentan. En un fragmento, el avance se calcula con el tiempo que informa ffmpeg.

### Errores

Si yt-dlp falla, se muestran sus líneas `ERROR:` o, si no hay ninguna, las 15 últimas. La app añade una explicación cuando yt-dlp lleva más de 90 días sin actualizarse, cuando el sitio pide iniciar sesión y cuando Windows impide leer las cookies.

### Temas

El botón de sol o luna de la barra de menú cambia entre el tema claro y el oscuro sin reiniciar la app. `Theme` guarda una paleta por tema y la aplica a las ventanas abiertas; los controles de `ThemedControls.cs` se dibujan con ella. Con el contraste alto de Windows se usan los colores del sistema.

### yt-dlp y ffmpeg

yt-dlp se busca en este orden:

1. El `PATH` del proceso, el actual del registro y la carpeta de accesos de winget.
2. Las carpetas de instalación de winget y de Python (pip).
3. El módulo `yt_dlp` de `python` o `py`.

Al leer el `PATH` del registro, lo recién instalado se encuentra sin reiniciar la app. ffmpeg se busca en las mismas carpetas del `PATH` y junto a yt-dlp.

| Operación | Métodos, por orden |
|---|---|
| Instalar yt-dlp | winget (`yt-dlp.yt-dlp`), pip |
| Actualizar yt-dlp | `yt-dlp -U`, winget, pip. Si es un módulo de Python, solo pip |
| Instalar ffmpeg | winget (`yt-dlp.FFmpeg`) |

## Configuración

Las preferencias están en `%APPDATA%\MediaGrab\settings.json`. Se guardan al añadir descargas a la cola y al cerrar la app. Si el archivo no existe o está dañado, se usan los valores por defecto.

| Clave | Por defecto | Valores |
|---|---|---|
| `DownloadFolder` | `null` | Ruta. Con `null` se usa `Downloads` del usuario |
| `DownloadFormat` | `"Mp4"` | `"Mp4"` o `"Mp3"` |
| `VideoQuality` | `0` | Altura máxima en píxeles; `0` es la mejor |
| `AudioQuality` | `0` | Bitrate en kbps; `0` es la mejor |
| `PreferCompatible` | `false` | `true` o `false` |
| `EmbedMetadata` | `true` | `true` o `false` |
| `SubtitleLanguages` | `""` | Códigos de los idiomas que ofrece la app; vacío, sin subtítulos |
| `CookiesBrowser` | `""` | `firefox`, `edge`, `chrome`, `brave`, `opera`, `vivaldi` o vacío |
| `ShowAdvancedOptions` | `false` | Si `Más opciones` está abierto |
| `DarkMode` | `true` | `false` para el tema claro |
| `CheckUpdatesOnStartup` | `true` | `true` o `false` |
| `LastUpdateCheck` | `"0001-01-01T00:00:00"` | Fecha UTC de la última comprobación automática |

Los subtítulos admiten español, inglés, español e inglés, francés, alemán, italiano y portugués. Un valor de `SubtitleLanguages` o `CookiesBrowser` que no esté en la lista de la app se ignora.

El fragmento admite segundos (`90`), `minutos:segundos` (`1:30`) u `horas:minutos:segundos` (`1:02:03`). No se guarda: se borra al añadir la descarga, para no recortar la siguiente por error.

## Formatos de datos

El historial está en `%APPDATA%\MediaGrab\history.json`. Es una lista con las 300 descargas más recientes, de la más nueva a la más antigua:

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

`Quality` sigue el mismo criterio que las preferencias. `FilePath` contiene la carpeta de destino si no se conoce el archivo final.

## Actualización de MediaGrab

`UpdateChecker` consulta la última release y `AppUpdater` descarga en `%LOCALAPPDATA%\MediaGrab\Updates` el archivo que corresponde a la arquitectura y al tipo de instalación. Solo lo ejecuta si su SHA-256 coincide con el que publica la API de GitHub.

| Copia | Cómo se reconoce | Cómo se actualiza |
|---|---|---|
| Instalada | Tiene `unins000.exe` al lado | Ejecuta el instalador nuevo con `/SILENT /RELAUNCH=1`, que vuelve a abrir la app |
| Portable | Un único `.exe` en una carpeta con permiso de escritura | El portable nuevo se abre con `--apply-update`, espera a que se cierre el antiguo, lo sustituye conservando su nombre y lo abre |
| Otras: winget, compilación de desarrollo o carpeta protegida | El resto | Abre la página de la release |

Las versiones antiguas dependen de los nombres `-win-ARQ-setup.exe` y `-win-ARQ-portable.exe`, y de los argumentos `/RELAUNCH=1` y `--apply-update`: no deben cambiar.

## Conexiones de red

| Destino | Cuándo |
|---|---|
| Sitio del enlace, a través de yt-dlp | Al pedir la vista previa, leer una lista o descargar |
| Servidor de la miniatura | Al mostrar la vista previa |
| API de GitHub | Al iniciar, como mucho una vez al día, y con `Ayuda > Buscar actualizaciones` |
| Descargas de GitHub | Al aceptar una actualización de MediaGrab |
| winget, pip o el servidor de yt-dlp | Al instalar o actualizar yt-dlp o ffmpeg |

La comprobación al iniciar se desactiva en `Ayuda > Buscar actualizaciones al iniciar`. MediaGrab no envía el historial ni las preferencias.

## Compilación

Hace falta el [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0). `global.json` pide la versión 10.0.100 o una posterior de la rama 10.0; un SDK de .NET 11 no sirve por sí solo.

```powershell
dotnet build
dotnet run --project src/MediaGrab
```

Las advertencias se tratan como errores. Para editar la interfaz con el diseñador, usa Visual Studio 2026 o posterior.

### Archivos de la release

```powershell
.\build.ps1
```

Necesita también [Inno Setup 6](https://jrsoftware.org/isdl.php). Ejecuta las pruebas y, si pasan, vacía `dist/` y genera, para `x64`, `x86` y `arm64`:

| Archivo | Contenido |
|---|---|
| `MediaGrab-X.Y.Z-win-ARQ-setup.exe` | Instalador |
| `MediaGrab-X.Y.Z-win-ARQ-portable.exe` | Ejecutable único con .NET incluido |
| `SHA256SUMS` | Hashes de los instaladores y portables |
| `RELEASE_NOTES.md` | Descripción de la release, sacada de `CHANGELOG.md` |
| `winget\` | Manifiestos para enviar la versión a winget |

| Parámetro | Efecto |
|---|---|
| `-SkipTests` | No ejecuta las pruebas |
| `-Tag` | Etiqueta de la release. Debe ser `v` y la versión del proyecto |
| `-InnoSetup` | Ruta de `ISCC.exe`, si no se encuentra sola |

El instalador copia el portable en `%LOCALAPPDATA%\Programs\MediaGrab`, solo para el usuario actual. Reconoce las instalaciones anteriores por su `AppId`, que no debe cambiar. Al desinstalar no se borran las preferencias ni el historial.

`THIRD-PARTY-NOTICES.txt` reúne los avisos de .NET y Windows Forms. Revísalo al cambiar de versión de .NET.

### Logo e icono

`tools/make_logo.py` genera `logo.png`, `app.ico` y una imagen de revisión en la carpeta indicada, que debe existir. Necesita Python y Pillow:

```powershell
pip install pillow
mkdir logo
python tools/make_logo.py logo
```

Después, copia `logo.png` a `docs/images/` y `app.ico` a `src/MediaGrab/Assets/`.

## Pruebas

```powershell
dotnet test
```

Las pruebas usan xUnit, no necesitan conexión, yt-dlp ni ffmpeg, y cubren:

| Archivo | Qué comprueba |
|---|---|
| `AppUpdaterTests.cs` | Archivo que corresponde a cada instalación, hash y sustitución |
| `DownloadProgressTrackerTests.cs` | Progreso, listas, fragmentos y subtítulos |
| `DownloadQueueTests.cs` | Orden, cancelación, reintentos y fallos |
| `InputTests.cs` | Enlaces, fragmentos, versiones nuevas e historial |
| `LicensesFormTests.cs` | Que las licencias van incluidas en el ejecutable |
| `MediaInfoReaderTests.cs` | Información de vídeos y listas, y elección de calidad |
| `ProcessRunnerTests.cs` | Salida, código de salida y cancelación de procesos |
| `YtDlpDownloaderTests.cs` | Argumentos, nombres de archivo y mensajes de error |

La interfaz no tiene pruebas automáticas.

## Publicación

1. Cambia `<Version>` en `src/MediaGrab/MediaGrab.csproj`.
2. Añade a `CHANGELOG.md` una sección con ese número. Sin ella, `build.ps1` falla.
3. Actualiza la versión de la insignia en `README.md` y `README.en.md`.
4. Sube una etiqueta con el mismo número, precedido de `v`:

   ```powershell
   git tag v1.4.0
   git push origin v1.4.0
   ```

5. Revisa el borrador que crea GitHub Actions y publícalo.

El flujo `ci.yml` se ejecuta con cada cambio en `master` o `main`, con cada pull request y con cada etiqueta de versión. Ejecuta `build.ps1` y guarda `dist/` como el artefacto `MediaGrab`. Si es una etiqueta, además crea la release en borrador con los instaladores, los portables, `SHA256SUMS` y la descripción.

### winget

Los manifiestos contienen los hashes de los portables, así que hay que enviar los de la misma ejecución que publicó la release:

1. Descarga el artefacto `MediaGrab` de esa ejecución de GitHub Actions.
2. Envía su carpeta `winget` con [wingetcreate](https://github.com/microsoft/winget-create):

   ```powershell
   wingetcreate submit winget
   ```
