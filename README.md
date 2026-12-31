<p align="center">
	<a href="README.md"><img src="https://img.shields.io/badge/Espa%C3%B1ol-238636?style=for-the-badge" alt="Español (idioma actual)" /></a>
	<a href="README.en.md"><img src="https://img.shields.io/badge/English-30363D?style=for-the-badge" alt="Read in English" /></a>
</p>

<p align="center">
	<img src="docs/images/logo.png" alt="Logo de MediaGrab" width="140" />
</p>

<h1 align="center">MediaGrab</h1>

<p align="center">
	<a href="https://github.com/FranciscoFdez05/MediaGrab/releases/latest"><img src="https://img.shields.io/badge/versi%C3%B3n-1.4.0-3DDC97" alt="Versión 1.4.0" /></a>
	<a href="https://github.com/FranciscoFdez05/MediaGrab/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/FranciscoFdez05/MediaGrab/ci.yml?branch=master&label=CI&logo=github" alt="Estado del CI" /></a>
	<a href="LICENSE"><img src="https://img.shields.io/badge/licencia-MIT-blue" alt="Licencia MIT" /></a>
</p>

<p align="center">
	<img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4" alt="Windows 10 y 11" />
	<img src="https://img.shields.io/badge/arquitectura-x64%20%7C%20x86%20%7C%20ARM64-6E7681" alt="Arquitecturas x64, x86 y ARM64" />
	<img src="https://img.shields.io/badge/C%23-14-512BD4" alt="C# 14" />
	<img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10" />
</p>

MediaGrab es una aplicación de escritorio para Windows que descarga vídeo (MP4) o audio (MP3) desde cualquier enlace compatible con [yt-dlp](https://github.com/yt-dlp/yt-dlp): YouTube, Vimeo, Twitch, redes sociales, enlaces directos a archivos y [muchos sitios más](https://github.com/yt-dlp/yt-dlp/blob/master/supportedsites.md). Es para quien quiere usar yt-dlp sin escribir comandos: pegas el enlace, eliges carpeta, formato y calidad, y descargas.

> [!NOTE]
> MediaGrab es un proyecto independiente. No es un producto oficial de yt-dlp, FFmpeg, YouTube ni de los demás sitios mencionados, ni está respaldado por ellos.

<p align="center">
	<img src="assets/preview.png" alt="Ventana principal de MediaGrab" width="840" />
</p>

## ✨ Características ✨

- Vídeo MP4 o audio MP3, con la calidad que elijas: hasta 4K en vídeo y de 128 a 320 kbps en audio.
- Cola de descargas: añade varios enlaces a la vez y cancela, reintenta o quita cada uno.
- Listas de reproducción, que se añaden a la cola vídeo a vídeo.
- Vista previa con miniatura, título, autor, duración y calidades que ofrece el vídeo.
- Descarga de un fragmento, indicando inicio y fin.
- Subtítulos, metadatos y carátula.
- Modo de máxima compatibilidad (H.264 y AAC) para televisores y reproductores antiguos.
- Cookies del navegador para vídeos privados o con restricción de edad.
- Historial para abrir o repetir descargas anteriores.
- El enlace se rellena solo al copiarlo y volver a la app; también se puede pegar o arrastrar desde el navegador.
- Progreso con velocidad y tiempo restante, también en el icono de la barra de tareas.
- Al terminar, abre la carpeta con el archivo ya seleccionado.
- Recuerda la carpeta, el formato, la calidad y las opciones entre sesiones.
- Instala yt-dlp y ffmpeg si faltan, y actualiza yt-dlp desde la propia app.
- Avisa cuando hay una versión nueva de MediaGrab y la instala si aceptas.
- Tema claro y oscuro.
- Se ve nítida en pantallas con escalado y al moverla entre monitores.

## 🖥 Requisitos

**Para usarlo**

| Requisito | Detalle |
|---|---|
| Sistema | Windows 10 (1809 o posterior) u 11, de 64 bits, de 32 bits o ARM |
| [yt-dlp](https://github.com/yt-dlp/yt-dlp) | La app ofrece instalarlo si no lo encuentra |
| [ffmpeg](https://ffmpeg.org/) | Une vídeo y audio y crea los MP3. La app también ofrece instalarlo |

**Para compilarlo**

| Requisito | Detalle |
|---|---|
| [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) | Tiene que ser una versión 10.0.x: con solo un SDK posterior, `global.json` impide compilar |
| [Inno Setup 6](https://jrsoftware.org/isdl.php) | Solo para generar los archivos de la release |
| Visual Studio 2026 | Opcional, para editar la interfaz con el diseñador |

## 📦 Guía de instalación ⚙

### Descargar MediaGrab

1. Abre la [última release](https://github.com/FranciscoFdez05/MediaGrab/releases/latest) y descarga el archivo que termina así, según tu equipo:

   | Equipo | Instalador | Portable |
   |---|---|---|
   | 64 bits (lo habitual) | `x64-setup.exe` | `x64-portable.exe` |
   | 32 bits | `x86-setup.exe` | `x86-portable.exe` |
   | Procesador ARM | `arm64-setup.exe` | `arm64-portable.exe` |

2. Ábrelo. El instalador crea el acceso en el menú Inicio y no pide permisos de administrador; el portable funciona directamente, sin instalar nada. Los dos incluyen .NET.
3. Si Windows SmartScreen avisa, pulsa *Más información* → *Ejecutar de todas formas*. Ocurre porque el ejecutable no está firmado.
4. Si falta yt-dlp o ffmpeg, acepta cuando la app ofrezca instalarlos.

`SHA256SUMS` contiene los hashes para comprobar la descarga:

```powershell
Get-FileHash .\MediaGrab-1.4.0-win-x64-setup.exe -Algorithm SHA256
```

Cuando haya una versión nueva, pulsa `Actualizar` en el aviso o usa `Ayuda > Buscar actualizaciones`. La 1.3.0 y las anteriores se actualizan a mano: instala la versión nueva encima o sustituye el portable. En ambos casos, las preferencias y el historial se conservan. También se conservan al desinstalar; si no los quieres, borra `%APPDATA%\MediaGrab`.

### Instalar yt-dlp y ffmpeg a mano

El paquete de winget de yt-dlp instala también ffmpeg y Deno, que yt-dlp recomienda para YouTube:

```powershell
winget install --id yt-dlp.yt-dlp --exact
```

### Compilar desde el código

```powershell
git clone https://github.com/FranciscoFdez05/MediaGrab.git
cd MediaGrab
dotnet run --project src/MediaGrab
```

Para generar los instaladores y portables de la release en `dist/`:

```powershell
.\build.ps1
```

## 📋 Guía de uso 🕹

### Primeros pasos

1. Copia un enlace y vuelve a MediaGrab: se rellena solo. También puedes usar `Pegar`, que admite varios enlaces a la vez, o arrastrarlo a la ventana.
2. Si quieres, pulsa `Ver vista previa`. Al pegar o arrastrar un único enlace se muestra sola, y `Calidad` pasa a ofrecer solo las de ese vídeo.
3. Elige la carpeta en `Guardar en`.
4. Selecciona `Vídeo (MP4)` o `Audio (MP3)` y la `Calidad`.
5. Pulsa `Descargar` o Intro. La descarga se añade a la cola y puedes seguir añadiendo más.
6. Haz doble clic en una descarga terminada para verla en su carpeta o, si ha fallado, para ver el motivo.

Si el enlace es de un vídeo de YouTube dentro de una lista, la app pregunta si quieres la lista completa o solo ese vídeo.

### Más opciones

<p align="center">
	<img src="assets/options.png" alt="MediaGrab con el panel Más opciones abierto" width="840" />
</p>

| Opción | Por defecto | Para qué sirve |
|---|---|---|
| `Máxima compatibilidad (H.264)` | Desactivada | Prefiere H.264 y AAC. En algunos sitios limita la resolución a 1080p |
| `Guardar metadatos y carátula` | Activada | Guarda título, autor y capítulos. La carátula se añade a los MP3 |
| `Subtítulos` | `Sin subtítulos` | Los incluye en el MP4 y los guarda como `.srt`. Si no hay propios, usa los automáticos |
| `Cookies de` | `No usar` | Usa la sesión iniciada en ese navegador |
| `Fragmento desde … hasta` | Vacío | Descarga solo una parte, por ejemplo de `1:30` a `2:45` |

### Otros ajustes

| Ajuste | Por defecto | Dónde se cambia |
|---|---|---|
| Carpeta | `Downloads` de tu usuario | `Guardar en` |
| Formato | `Vídeo (MP4)` | `Formato` |
| Calidad | `La mejor` | `Calidad`; se recuerda por separado para vídeo y audio |
| Tema | Oscuro | Botón de sol o luna, a la derecha de la barra de menú |
| Buscar actualizaciones | Activado, una vez al día como mucho | `Ayuda > Buscar actualizaciones al iniciar` |

Las preferencias y el historial se guardan solo en tu equipo, en `%APPDATA%\MediaGrab`.

### Atajos

| Tecla | Acción |
|---|---|
| Intro | Descargar |
| `Esc` | Cancelar la descarga en curso |
| `Ctrl+E` | Abrir la carpeta de descargas |
| `Ctrl+H` | Abrir el historial |
| `Supr` | Quitar de la cola lo seleccionado |

### Limitaciones

- La interfaz está solo en español.
- Las descargas se hacen de una en una, en orden.
- La cola no se conserva al cerrar la app; el historial, sí.
- Los subtítulos no están disponibles en MP3 ni al descargar un fragmento.
- Si MediaGrab está en una carpeta protegida o se instaló con winget, el aviso de versión nueva solo abre la página de descarga.

### Problemas frecuentes

| Problema | Solución |
|---|---|
| Un sitio empieza a fallar, por ejemplo con *HTTP Error 403* | `Herramientas > Actualizar yt-dlp` |
| El sitio pide iniciar sesión | Entra con tu navegador y elígelo en `Más opciones > Cookies de` |
| No se pueden leer las cookies de Chrome o Edge | Windows suele bloquearlas: usa Firefox |
| Aparece `Falta ffmpeg · Instalar` abajo a la derecha | Púlsalo para instalarlo |
| `Actualizar yt-dlp` está desactivado | Espera a que termine la cola |

### Documentación

- [Documentación completa](DOCUMENTACION.md)
- [Historial de cambios](CHANGELOG.md)

## 🤝 Contribuciones 🤝

1. Haz un fork del repositorio y crea una rama: `git checkout -b mi-cambio`.
2. Haz tus cambios y comprueba que pasan las pruebas:

   ```powershell
   dotnet test
   ```

3. Sube la rama y abre un Pull Request. El CI repite las pruebas y la compilación.

### Publicar una versión

1. Cambia `<Version>` en `src/MediaGrab/MediaGrab.csproj` y añade su sección a [CHANGELOG.md](CHANGELOG.md).
2. Sube una etiqueta con el mismo número, precedido de `v`:

   ```powershell
   git tag v1.4.0
   git push origin v1.4.0
   ```

GitHub Actions ejecuta las pruebas, compila y crea la release en borrador, que hay que revisar y publicar. Los detalles, incluido winget, están en la [documentación](DOCUMENTACION.md#publicación).

## 📜 Licencia

MediaGrab se distribuye con la licencia [MIT](LICENSE).

yt-dlp y ffmpeg son proyectos independientes con sus propias licencias. MediaGrab no los incluye: usa los que hay instalados en el equipo. Las licencias de .NET, que sí va incluido, están en [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) y en `Ayuda > Licencias`.

Descarga solo contenido que tengas derecho a descargar y respeta las condiciones de uso de cada sitio.

---

<p align="center">Developed with ❤ by <a href="https://github.com/FranciscoFdez05">Francisco</a></p>
