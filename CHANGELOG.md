# Changelog

Todos los cambios relevantes de MediaGrab se documentan aquí.
El formato sigue [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/) y el proyecto usa [versionado semántico](https://semver.org/lang/es/).

## [1.4.0] - 2026-12-31

### Cambiado
- **Aspecto nuevo**: tarjetas, controles redondeados y una paleta azul marino en todas las ventanas. El tema oscuro es ahora el predeterminado; quien ya usaba la 1.3.0 conserva el suyo.
- Las listas desplegables tienen esquinas redondeadas, filas más altas y una marca en la opción elegida. **Más opciones** es ahora un botón.

### Añadido
- **Actualización desde la app**: al aceptar el aviso de versión nueva, MediaGrab la descarga, comprueba su hash, la instala y se vuelve a abrir. Antes solo abría la página de descarga. Funciona con el instalador y con el portable a partir de esta versión: para pasar de la 1.3.0 a la 1.4.0 hay que instalarla encima o sustituir el portable, y las preferencias y el historial se conservan.
- **Indicador de estado** en la barra de menú: listo, trabajando, descargando o falta un componente.

## [1.3.0] - 2026-12-30

### Cambiado
- MediaGrab funciona ahora con **.NET 10**, que va dentro del programa: no hay que instalar nada aparte. La 1.2.0 usaba .NET Framework 4.7.2. A cambio, el ejecutable ocupa unos 47 MB en lugar de 0,2 MB.
- Los archivos de la release cambian de nombre. El ejecutable, que antes era `MediaGrab.exe`, pasa a ser `MediaGrab-1.3.0-win-x64-portable.exe`. Las preferencias de la 1.2.0 se conservan.
- El nombre de los vídeos y audios descargados incluye el ID y la resolución o el bitrate, por ejemplo `Título [aqz-KE-bpKQ] 1080p.mp4`.
- La ventana se puede redimensionar también a lo alto.
- La app arranca antes: ya no ejecuta yt-dlp solo para localizarlo.

### Añadido
- **Instalador** (`MediaGrab-1.3.0-win-x64-setup.exe`), con acceso en el menú Inicio, icono de escritorio opcional y desinstalador. No pide permisos de administrador y sirve también para actualizar.
- Versiones para Windows de 32 bits (`win-x86`) y para equipos con procesador ARM (`win-arm64`), con instalador y portable.
- **Cola de descargas**: pega varios enlaces a la vez y sigue añadiendo mientras se descarga. Cada descarga se puede cancelar, reintentar o quitar.
- **Vista previa** con miniatura, título, duración y las calidades que ofrece realmente el vídeo.
- **Listas de reproducción**: se añaden a la cola vídeo a vídeo. Si el enlace es de un vídeo dentro de una lista, la app pregunta qué quieres descargar.
- **Más opciones**: máxima compatibilidad (H.264 + AAC), metadatos y carátula, subtítulos, cookies del navegador y descarga de un fragmento.
- **Historial** de descargas (`Ctrl+H`), para abrir el archivo o repetir la descarga.
- Calidades de 1440p y 2160p (4K).
- Detecta si falta ffmpeg y ofrece instalarlo.
- **Tema claro y oscuro**: se cambia al momento con el botón de la derecha de la barra de menú, y la app recuerda la elección.
- Avisa cuando hay una versión nueva de MediaGrab. Se puede desactivar en el menú **Ayuda**.
- **Ayuda > Licencias** muestra la licencia de MediaGrab y las de los componentes que incluye.

### Corregido
- Un vídeo abierto desde una lista de YouTube ya no descarga la lista entera sin avisar.
- Dos vídeos con el mismo título, o el mismo vídeo en otra calidad, ya no se dan por descargados.
- La barra de progreso ya no se queda al 100 % desde el primer vídeo de una lista.
- Los acentos y símbolos de títulos y errores ya no aparecen corruptos.
- Las carpetas con `%` en el nombre ya no alteran la ruta de descarga.

## [1.2.0] - 2026-10-19

**YT Downloader pasa a llamarse MediaGrab**, porque descarga desde cualquier URL compatible con yt-dlp, no solo desde YouTube.

### Añadido
- Selector de calidad: de 360p a la mejor disponible para vídeo, y de 128 a 320 kbps para audio.
- El enlace se pega solo al volver a la app después de copiarlo; también hay botón **Pegar** y se puede arrastrar desde el navegador.
- Progreso con velocidad y tiempo restante, también en el icono de la barra de tareas.
- Cancelar una descarga con el botón **Cancelar** o con `Esc`.
- **Mostrar en la carpeta** al terminar, con el archivo ya seleccionado en el Explorador.
- Menú **Herramientas** para comprobar, instalar o actualizar yt-dlp; la versión instalada se ve en la barra de estado.
- Recuerda la carpeta, el formato y la calidad entre sesiones.
- Se ve nítida en pantallas con escalado (125 %, 150 %…).

### Cambiado
- Interfaz renovada y en español, con nuevo logo.
- Los errores se muestran en la propia ventana, con el detalle a un clic, en lugar de en ventanas emergentes.

### Corregido
- La barra de progreso ya no se queda en el 50 % en sitios que sirven vídeo y audio en un solo archivo.
- Enlaces o carpetas con comillas o caracteres especiales ya no rompen la descarga.
- La instalación con winget ya no puede quedarse colgada esperando a que se acepten sus condiciones.
- Cancelar o cerrar la app ya no deja procesos de yt-dlp o ffmpeg en segundo plano.

## [1.1.0] - 2026-08-27

### Añadido
- Botones para comprobar, instalar (con winget o pip) y actualizar yt-dlp.
- La barra de progreso sigue el avance real de la descarga.

## [1.0.0]

Primera versión publicada, como **YT Downloader**: descarga en MP4 o MP3 con yt-dlp.

[1.4.0]: https://github.com/FranciscoFdez05/MediaGrab/releases/tag/v1.4.0
[1.3.0]: https://github.com/FranciscoFdez05/MediaGrab/releases/tag/v1.3.0
[1.2.0]: https://github.com/FranciscoFdez05/MediaGrab/releases/tag/1.2.0
[1.1.0]: https://github.com/FranciscoFdez05/MediaGrab/releases/tag/1.1
[1.0.0]: https://github.com/FranciscoFdez05/MediaGrab/releases
