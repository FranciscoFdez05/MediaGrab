using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MediaGrab.Infrastructure;
using MediaGrab.Models;
using MediaGrab.Services;

namespace MediaGrab.UI;

public partial class MainForm : Form
{
    private const string AppTitle = "MediaGrab";
    private const string ProjectUrl = "https://github.com/FranciscoFdez05/MediaGrab";
    private const string LatestReleaseUrl = ProjectUrl + "/releases/latest";
    private const string SupportedSitesUrl = "https://github.com/yt-dlp/yt-dlp/blob/master/supportedsites.md";

    /// <summary>Ancho mínimo de la ventana en píxeles lógicos (a 96 ppp).</summary>
    private const int MinimumLogicalWidth = 650;

    /// <summary>Altura mínima de la cola, con su tarjeta, en píxeles lógicos.</summary>
    private const int MinimumLogicalQueueHeight = 210;

    /// <summary>A partir de este número de vídeos se pide confirmación antes de añadir una lista.</summary>
    private const int LargePlaylistSize = 25;

    private enum ResultAction
    {
        None,
        ShowFile,
        ShowDetails,
        UpdateApp
    }

    private readonly YtDlpLocator locator = new YtDlpLocator();
    private readonly YtDlpDownloader downloader = new YtDlpDownloader();
    private readonly YtDlpInstaller installer;
    private readonly AppSettings settings = AppSettings.Load();

    private readonly DownloadHistory history = new DownloadHistory();
    private readonly DownloadQueue queue;

    /// <summary>No es null durante una operación que se puede cancelar: leer una lista o descargar una actualización.</summary>
    private CancellationTokenSource operationCancellation;

    /// <summary>Vista previa en curso o mostrada, y el enlace al que corresponde.</summary>
    private CancellationTokenSource previewCancellation;
    private MediaInfo previewInfo;
    private string previewUrl;

    private bool isBusy;
    private bool closeWhenIdle;

    private ResultAction resultAction;
    private string resultFilePath;
    private string resultDetails;

    /// <summary>Versión nueva de MediaGrab, si se ha encontrado alguna.</summary>
    private AppRelease availableUpdate;

    private int videoQuality;
    private int audioQuality;
    private string lastAutoPastedUrl;

    public MainForm()
    {
        // Antes de crear los controles, para que la ventana ya se abra con el tema elegido.
        Theme.SetDark(settings.DarkMode);
        InitializeComponent();
        ApplyTheme();
        installer = new YtDlpInstaller(locator);

        queue = new DownloadQueue(DownloadAsync);
        queuePanel.Bind(queue);
        queue.ItemChanged += Queue_ItemChanged;
        queue.Finished += Queue_Finished;
    }

    /// <summary>Versión de la aplicación en formato corto (p.ej. "1.2.0"), tomada del ensamblado.</summary>
    private static string AppVersion
    {
        get
        {
            Version version = typeof(MainForm).Assembly.GetName().Version;
            return $"{version.Major}.{version.Minor}.{version.Build}";
        }
    }

    private DownloadFormat SelectedFormat => radioButtonMp3.Checked ? DownloadFormat.Mp3 : DownloadFormat.Mp4;

    private int SelectedQuality => (comboBoxQuality.SelectedItem as QualityOption)?.Value ?? 0;

    #region Ventana

    private async void MainForm_Load(object sender, EventArgs e)
    {
        Text = $"{AppTitle} {AppVersion}";

        LoadSettings();
        PopulateQualityOptions();
        advancedPanel.SetFormat(SelectedFormat);
        comboBoxQuality.SelectionChangeCommitted += ComboBoxQuality_SelectionChangeCommitted;

        RefreshProgress();
        ClearResult();
        ShowAdvancedOptions(settings.ShowAdvancedOptions);

        _ = Task.Run(AppUpdater.CleanUp);
        await RefreshYtDlpStatusAsync(refresh: false);
        await CheckUpdatesOnStartupAsync();
    }

    private void MainForm_Activated(object sender, EventArgs e)
    {
        // Si el usuario acaba de copiar un enlace en el navegador, se rellena solo.
        if (isBusy || textBoxUrl.TextLength > 0)
        {
            return;
        }

        string url = TryGetClipboardText();
        if (WebLinks.IsWebUrl(url) && url != lastAutoPastedUrl)
        {
            lastAutoPastedUrl = url;
            textBoxUrl.Text = url;

            // La vista previa no se pide sola aquí: abriría enlaces que quizá se copiaron para otra cosa.
            if (!queue.IsRunning)
            {
                SetStatus("Enlace pegado desde el portapapeles.");
            }
        }
    }

    private void MainForm_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Escape)
        {
            return;
        }

        if (operationCancellation != null)
        {
            operationCancellation.Cancel();
            e.Handled = true;
        }
        else if (queue.Current is { } current)
        {
            queue.Cancel(current);
            e.Handled = true;
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Un cuadro de texto de una línea solo pega la primera: se intercepta para admitir varios enlaces.
        if (keyData == (Keys.Control | Keys.V) && textBoxUrl.Focused && TryPasteLinks(TryGetClipboardText()))
        {
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        bool forced = e.CloseReason == CloseReason.WindowsShutDown || e.CloseReason == CloseReason.TaskManagerClosing;

        if (!isBusy && !queue.IsRunning)
        {
            CancelPreview();
            SaveSettings();
            return;
        }

        if (queue.IsRunning || operationCancellation != null)
        {
            if (forced || closeWhenIdle || Confirm("Hay descargas en curso. ¿Quieres cancelarlas y salir?", "Descargas en curso"))
            {
                // Se cierra cuando el proceso de yt-dlp haya terminado, para no dejarlo huérfano.
                closeWhenIdle = true;
                operationCancellation?.Cancel();
                queue.CancelAll();

                // Pudo terminar mientras se mostraba la pregunta: entonces ya no habrá aviso de fin.
                CloseIfRequested();
            }
        }
        else if (!forced)
        {
            ShowWarning("Espera a que termine la operación con yt-dlp antes de cerrar.", AppTitle);
        }

        e.Cancel = !forced;
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        // Los límites de tamaño están en píxeles físicos: se recalculan para el nuevo DPI.
        MinimumSize = Size.Empty;
        base.OnDpiChanged(e);
        BeginInvoke(new Action(UpdateMinimumSize));
    }

    /// <summary>La ventana nunca puede ser tan pequeña que oculte los campos o la cola.</summary>
    private void UpdateMinimumSize()
    {
        int borders = Height - ClientSize.Height;
        int content = menuStrip.Height + layout.Height + LogicalToDeviceUnits(MinimumLogicalQueueHeight) + statusStrip.Height;

        MinimumSize = new Size(LogicalToDeviceUnits(MinimumLogicalWidth), borders + content);
    }

    private void ButtonAdvanced_Click(object sender, EventArgs e)
    {
        ShowAdvancedOptions(!settings.ShowAdvancedOptions);
    }

    private void ShowAdvancedOptions(bool show)
    {
        settings.ShowAdvancedOptions = show;
        buttonAdvanced.Text = show ? "Menos opciones" : "Más opciones";
        buttonAdvanced.Arrow = show ? ButtonArrow.Up : ButtonArrow.Down;

        int previousHeight = layout.Height;
        advancedPanel.Visible = show;
        layout.PerformLayout();

        // La ventana crece o encoge lo mismo que el panel, para que la cola conserve su tamaño.
        MinimumSize = Size.Empty;
        if (WindowState == FormWindowState.Normal)
        {
            Height += layout.Height - previousHeight;
        }

        UpdateMinimumSize();
    }

    #endregion

    #region Entrada de datos

    private void ButtonPaste_Click(object sender, EventArgs e)
    {
        string text = TryGetClipboardText();

        if (string.IsNullOrEmpty(text))
        {
            ShowResult("El portapapeles no contiene ningún enlace.", Theme.Warning);
            return;
        }

        if (!TryPasteLinks(text))
        {
            textBoxUrl.Text = text;
        }

        textBoxUrl.Focus();
        textBoxUrl.SelectAll();
    }

    /// <summary>Rellena el campo con los enlaces del texto. Devuelve false si no contiene ninguno.</summary>
    private bool TryPasteLinks(string text)
    {
        IReadOnlyList<string> links = WebLinks.Extract(text);

        if (links.Count == 0)
        {
            return false;
        }

        textBoxUrl.Text = string.Join(" ", links);
        textBoxUrl.SelectAll();

        if (links.Count == 1)
        {
            _ = PreviewAsync(links[0]);
        }
        else
        {
            ShowResult($"{links.Count} enlaces listos para descargar.", Theme.Text);
        }

        return true;
    }

    private void TextBoxUrl_TextChanged(object sender, EventArgs e)
    {
        if (!isBusy && resultAction == ResultAction.None)
        {
            ClearResult();
        }

        if (previewUrl != null && textBoxUrl.Text.Trim() != previewUrl)
        {
            ClearPreview();
        }
    }

    private void Url_DragEnter(object sender, DragEventArgs e)
    {
        e.Effect = !isBusy && WebLinks.Extract(GetDroppedText(e.Data)).Count > 0 ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private void Url_DragDrop(object sender, DragEventArgs e)
    {
        if (!isBusy && TryPasteLinks(GetDroppedText(e.Data)))
        {
            Activate();
            buttonDownload.Focus();
        }
    }

    private void ButtonBrowseFolder_Click(object sender, EventArgs e)
    {
        using (FolderBrowserDialog dialog = new FolderBrowserDialog())
        {
            dialog.Description = "Elige la carpeta donde se guardarán las descargas.";

            if (Directory.Exists(textBoxFolder.Text))
            {
                dialog.SelectedPath = textBoxFolder.Text;
            }

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                textBoxFolder.Text = dialog.SelectedPath;
            }
        }
    }

    private void Format_CheckedChanged(object sender, EventArgs e)
    {
        if (((RadioButton)sender).Checked)
        {
            PopulateQualityOptions();
            advancedPanel.SetFormat(SelectedFormat);
        }
    }

    private void ComboBoxQuality_SelectionChangeCommitted(object sender, EventArgs e)
    {
        if (SelectedFormat == DownloadFormat.Mp3)
        {
            audioQuality = SelectedQuality;
        }
        else
        {
            videoQuality = SelectedQuality;
        }
    }

    private void PopulateQualityOptions()
    {
        IReadOnlyList<QualityOption> options = QualityOption.For(SelectedFormat, previewInfo?.Heights);
        int wanted = SelectedFormat == DownloadFormat.Mp3 ? audioQuality : videoQuality;

        comboBoxQuality.BeginUpdate();
        comboBoxQuality.Items.Clear();
        comboBoxQuality.Items.AddRange(options.ToArray<object>());
        comboBoxQuality.SelectedIndex = QualityOption.IndexOfClosest(options, wanted);
        comboBoxQuality.EndUpdate();
    }

    #endregion

    #region Vista previa

    private void PreviewPanel_PreviewRequested(object sender, EventArgs e)
    {
        string url = textBoxUrl.Text.Trim();

        if (!WebLinks.IsWebUrl(url))
        {
            ShowResult("Pega un único enlace para ver su vista previa.", Theme.Warning);
            textBoxUrl.Focus();
            return;
        }

        _ = PreviewAsync(url);
    }

    private async Task PreviewAsync(string url)
    {
        ClearPreview();

        CancellationTokenSource cancellation = new CancellationTokenSource();
        previewCancellation = cancellation;
        previewUrl = url;
        previewPanel.ShowLoading();

        try
        {
            YtDlpCommand command = await locator.FindAsync();
            cancellation.Token.ThrowIfCancellationRequested();

            if (command == null)
            {
                previewPanel.ShowError("Hace falta yt-dlp: instálalo desde Herramientas > Comprobar yt-dlp.");
                return;
            }

            MediaInfo info = await MediaInfoReader.ReadAsync(
                command, url, wholePlaylist: false, advancedPanel.CookiesBrowser, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();

            previewInfo = info;
            previewPanel.ShowInfo(info);
            PopulateQualityOptions();

            Image thumbnail = await ThumbnailLoader.LoadAsync(info.ThumbnailUrl, cancellation.Token);
            if (cancellation.IsCancellationRequested)
            {
                thumbnail?.Dispose();
                return;
            }

            previewPanel.SetThumbnail(thumbnail);
        }
        catch (OperationCanceledException)
        {
            // El enlace ha cambiado o se ha empezado otra operación.
        }
        catch (Exception ex)
        {
            if (!cancellation.IsCancellationRequested)
            {
                previewPanel.ShowError(ex.Message.ReplaceLineEndings(" "));
            }
        }
        finally
        {
            if (previewCancellation == cancellation)
            {
                previewCancellation = null;
            }

            cancellation.Dispose();
        }
    }

    private void CancelPreview()
    {
        previewCancellation?.Cancel();
        previewCancellation = null;
    }

    private void ClearPreview()
    {
        CancelPreview();
        previewUrl = null;
        previewPanel.Clear();

        if (previewInfo != null)
        {
            previewInfo = null;
            PopulateQualityOptions();
        }
    }

        #endregion

    #region Descarga

    private async void ButtonDownload_Click(object sender, EventArgs e)
    {
        if (isBusy || !TryCreateRequests(out List<DownloadRequest> requests))
        {
            return;
        }

        // La información ya obtenida se aprovecha; si aún se estaba leyendo, no hace falta esperarla.
        MediaInfo knownInfo = previewInfo;
        CancelPreview();

        using (operationCancellation = new CancellationTokenSource())
        {
            CancellationToken token = operationCancellation.Token;
            await RunBusyAsync("Preparando la descarga...", () => EnqueueAsync(requests, knownInfo, token));
            operationCancellation = null;
        }

        CloseIfRequested();
    }

    /// <summary>Añade las peticiones a la cola; las listas de reproducción, vídeo a vídeo.</summary>
    private async Task<string> EnqueueAsync(List<DownloadRequest> requests, MediaInfo knownInfo, CancellationToken cancellationToken)
    {
        YtDlpCommand command = await EnsureToolsAsync();
        if (command == null)
        {
            return "Faltan componentes para descargar.";
        }

        int added = 0;

        foreach (DownloadRequest request in requests)
        {
            // La vista previa de un vídeo dentro de una lista solo describe el vídeo.
            MediaInfo info = request.WholePlaylist ? null : knownInfo;

            if (info == null && (request.WholePlaylist || WebLinks.IsPlaylistPage(request.Url)))
            {
                SetStatus("Leyendo la lista de reproducción...");

                try
                {
                    info = await MediaInfoReader.ReadAsync(
                        command, request.Url, wholePlaylist: true, request.CookiesBrowser, cancellationToken);
                }
                catch (MediaInfoException ex)
                {
                    ShowResult("✕  No se pudo leer la lista.", Theme.Error, ResultAction.ShowDetails, details: ex.Message);
                    continue;
                }
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (info?.IsPlaylist != true || info.Entries.Count == 0)
            {
                queue.Add(request, info?.Title);
                added++;
                continue;
            }

            if (info.Entries.Count > LargePlaylistSize &&
                !Confirm($"La lista «{info.Title}» tiene {info.Entries.Count} vídeos.\n\n¿Quieres añadirlos todos a la cola?", "Lista de reproducción"))
            {
                continue;
            }

            foreach (PlaylistEntry entry in info.Entries)
            {
                queue.Add(request with { Url = entry.Url, WholePlaylist = false }, entry.Title);
                added++;
            }
        }

        if (added == 0)
        {
            return "Listo";
        }

        SaveSettings();

        // Evita que el enlace recién usado se vuelva a pegar solo al regresar a la ventana.
        lastAutoPastedUrl = requests[^1].Url;
        textBoxUrl.Clear();
        ClearPreview();
        advancedPanel.ClearSection();

        return added == 1 ? "Añadida a la cola." : $"{added} descargas añadidas a la cola.";
    }

    /// <summary>Comprueba yt-dlp y ffmpeg, y ofrece instalar lo que falte. Devuelve null si algo sigue faltando.</summary>
    private async Task<YtDlpCommand> EnsureToolsAsync()
    {
        YtDlpCommand command = await locator.FindAsync() ?? await OfferInstallAsync();
        if (command == null)
        {
            ShowResult("Hace falta yt-dlp para descargar.", Theme.Warning);
            return null;
        }

        if (!FfmpegLocator.IsAvailable(command) && !await OfferInstallFfmpegAsync(command))
        {
            ShowResult("Hace falta ffmpeg para unir el vídeo y el audio y para crear los MP3.", Theme.Warning);
            return null;
        }

        return command;
    }

    /// <summary>Descarga lo pendiente. Con la interfaz ocupada espera: <see cref="RunBusyAsync"/> la llama al terminar.</summary>
    private async void StartQueue()
    {
        if (isBusy)
        {
            return;
        }

        if (closeWhenIdle)
        {
            queue.CancelAll();
        }

        UpdateMenus();

        try
        {
            await queue.RunAsync();
        }
        catch (Exception ex)
        {
            ShowError(ex.Message, "Error inesperado");
        }
    }

    private async Task<DownloadResult> DownloadAsync(
        DownloadRequest request, IProgress<DownloadProgress> progress, CancellationToken cancellationToken)
    {
        YtDlpCommand command = await locator.FindAsync();

        return command == null
            ? DownloadResult.Failed("yt-dlp no está disponible. Instálalo desde Herramientas > Comprobar yt-dlp.")
            : await downloader.DownloadAsync(command, request, progress, cancellationToken);
    }

    private void Queue_ItemChanged(QueueItem item)
    {
        switch (item.State)
        {
            case QueueItemState.Completed:
                history.Add(new HistoryEntry
                {
                    Date = DateTime.Now,
                    Title = item.Title,
                    Url = item.Request.Url,
                    Format = item.Request.Format,
                    Quality = item.Request.Quality,
                    FilePath = item.FilePath
                });
                ShowResult($"✓  Descargado: {item.Title}", Theme.Success, ResultAction.ShowFile, filePath: item.FilePath);
                break;
            case QueueItemState.Failed:
                ShowResult($"✕  No se pudo descargar: {item.Title}", Theme.Error, ResultAction.ShowDetails, details: item.ErrorDetails);
                break;
        }

        if (!isBusy)
        {
            RefreshProgress();
        }
    }

    private void Queue_Finished()
    {
        RefreshProgress();
        UpdateMenus();

        int failed = queue.Items.Count(item => item.State == QueueItemState.Failed);
        SetStatus(failed == 0 ? "Listo" : failed == 1 ? "Una descarga ha fallado." : $"{failed} descargas han fallado.");

        FlashIfInactive();
        CloseIfRequested();
    }

    private void OpenQueueItem(QueueItem item)
    {
        if (item.State == QueueItemState.Completed)
        {
            ShowInExplorer(item.FilePath);
        }
        else
        {
            ShowError(item.ErrorDetails, "Error al descargar");
        }
    }

    private bool TryCreateRequests(out List<DownloadRequest> requests)
    {
        requests = null;

        string text = textBoxUrl.Text.Trim();
        string folder = textBoxFolder.Text.Trim();

        if (text.Length == 0)
        {
            ShowResult("Pega un enlace para empezar.", Theme.Warning);
            textBoxUrl.Focus();
            return false;
        }

        if (folder.Length == 0)
        {
            ShowResult("Indica la carpeta donde guardar la descarga.", Theme.Warning);
            textBoxFolder.Focus();
            return false;
        }

        try
        {
            folder = Path.GetFullPath(folder);
        }
        catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
        {
            ShowResult("La carpeta de destino no es válida.", Theme.Warning);
            textBoxFolder.Focus();
            return false;
        }

        DownloadRequest common = new DownloadRequest(text, folder, SelectedFormat, SelectedQuality);
        if (!advancedPanel.TryApply(common, out common, out string error))
        {
            ShowAdvancedOptions(true);
            ShowResult(error, Theme.Warning);
            return false;
        }

        IReadOnlyList<string> links = WebLinks.Extract(text);
        if (links.Count > 1)
        {
            requests = links.Select(link => common with { Url = link }).ToList();
            return true;
        }

        if (WebLinks.IsVideoInPlaylist(text))
        {
            DialogResult answer = MessageBox.Show(
                this,
                "Este vídeo forma parte de una lista de reproducción.\n\n¿Quieres descargar la lista completa?\n\n" +
                "Sí: todos los vídeos de la lista.\nNo: solo este vídeo.",
                "Lista de reproducción",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);

            if (answer == DialogResult.Cancel)
            {
                return false;
            }

            common = common with { WholePlaylist = answer == DialogResult.Yes };
        }

        requests = [common];
        return true;
    }

    private async void LinkResultAction_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        switch (resultAction)
        {
            case ResultAction.ShowFile:
                ShowInExplorer(resultFilePath);
                break;
            case ResultAction.ShowDetails:
                ShowError(resultDetails, "Error al descargar");
                break;
            case ResultAction.UpdateApp:
                await OfferUpdateAsync(availableUpdate);
                break;
        }
    }

    #endregion

    #region yt-dlp

    private async void MenuCheckYtDlp_Click(object sender, EventArgs e)
    {
        CancelPreview();
        await RunBusyAsync("Comprobando yt-dlp...", CheckYtDlpAsync);
    }

    private async void MenuUpdateYtDlp_Click(object sender, EventArgs e)
    {
        // Windows no deja reemplazar yt-dlp.exe mientras se está usando.
        ClearPreview();
        await RunBusyAsync("Actualizando yt-dlp...", UpdateYtDlpAsync);
    }

    private void StatusYtDlp_Click(object sender, EventArgs e)
    {
        if (statusYtDlp.IsLink && !isBusy && !queue.IsRunning)
        {
            MenuCheckYtDlp_Click(sender, e);
        }
    }

    private async Task<string> CheckYtDlpAsync()
    {
        YtDlpCommand command = await locator.FindAsync(refresh: true);
        bool wasInstalled = command != null;

        if (!wasInstalled)
        {
            command = await OfferInstallAsync();
            if (command == null)
            {
                await RefreshYtDlpStatusAsync(refresh: false);
                return "yt-dlp no está disponible.";
            }
        }

        string version = await YtDlpInstaller.GetVersionAsync(command);
        bool hasFfmpeg = FfmpegLocator.IsAvailable(command) || await OfferInstallFfmpegAsync(command);
        ShowYtDlpVersion(command, version);

        ShowInfo(
            $"yt-dlp está {(wasInstalled ? "instalado" : "recién instalado")}.\r\n\r\nComando: {command}\r\nVersión: {version}\r\nffmpeg: {(hasFfmpeg ? "disponible" : "no instalado")}",
            wasInstalled ? "yt-dlp disponible" : "yt-dlp instalado");

        return "Listo";
    }

    private async Task<string> UpdateYtDlpAsync()
    {
        YtDlpCommand command = await locator.FindAsync(refresh: true);
        if (command == null)
        {
            ShowWarning(
                "yt-dlp no está instalado, así que no hay nada que actualizar.\r\n\r\nUsa Herramientas > Comprobar yt-dlp para instalarlo.",
                "yt-dlp no encontrado");
            return "yt-dlp no está disponible.";
        }

        string previousVersion = await YtDlpInstaller.GetVersionAsync(command);
        OperationResult result = await installer.UpdateAsync(command);

        if (!result.Success)
        {
            ShowError(result.Message, "No se pudo actualizar yt-dlp");
            return "No se pudo actualizar yt-dlp.";
        }

        YtDlpCommand updated = await locator.FindAsync(refresh: true) ?? command;
        string newVersion = await YtDlpInstaller.GetVersionAsync(updated);
        ShowYtDlpVersion(updated, newVersion);

        string summary = previousVersion == newVersion
            ? $"yt-dlp ya estaba en la última versión ({newVersion})."
            : $"yt-dlp se ha actualizado de la versión {previousVersion} a la {newVersion}.";

        ShowInfo(summary, "Actualizar yt-dlp");
        return "Listo";
    }

    /// <summary>
    /// Ofrece instalar yt-dlp. Devuelve el comando si queda disponible, o null si no.
    /// </summary>
    private async Task<YtDlpCommand> OfferInstallAsync()
    {
        if (!Confirm(
                "MediaGrab necesita yt-dlp para descargar y no lo encuentra en este equipo.\n\n¿Quieres instalarlo ahora?",
                "Instalar yt-dlp"))
        {
            return null;
        }

        SetStatus("Instalando yt-dlp...");

        OperationResult result = await installer.InstallAsync();
        if (!result.Success)
        {
            ShowError(result.Message, "No se pudo instalar yt-dlp");
            return null;
        }

        YtDlpCommand command = await locator.FindAsync();
        if (command == null)
        {
            ShowError("La instalación terminó, pero yt-dlp sigue sin estar disponible.", "Instalar yt-dlp");
            return null;
        }

        ShowYtDlpVersion(command, await YtDlpInstaller.GetVersionAsync(command));
        return command;
    }

    /// <summary>Ofrece instalar ffmpeg. Devuelve true si queda disponible.</summary>
    private async Task<bool> OfferInstallFfmpegAsync(YtDlpCommand command)
    {
        if (!Confirm(
                "MediaGrab necesita ffmpeg para unir el vídeo y el audio y para crear los MP3, y no lo encuentra en este equipo.\n\n¿Quieres instalarlo ahora?",
                "Instalar ffmpeg"))
        {
            return false;
        }

        SetStatus("Instalando ffmpeg...");

        OperationResult result = await YtDlpInstaller.InstallFfmpegAsync(command);
        if (!result.Success)
        {
            ShowError(result.Message, "No se pudo instalar ffmpeg");
            return false;
        }

        await RefreshYtDlpStatusAsync(refresh: false);
        return true;
    }

    private async Task RefreshYtDlpStatusAsync(bool refresh)
    {
        try
        {
            YtDlpCommand command = await locator.FindAsync(refresh);

            if (command == null)
            {
                statusYtDlp.Text = "yt-dlp no instalado · Instalar";
                statusYtDlp.IsLink = true;
                UpdateStatusPill();
                return;
            }

            ShowYtDlpVersion(command, await YtDlpInstaller.GetVersionAsync(command));
        }
        catch (Exception ex) when (!(ex is OutOfMemoryException))
        {
            // Es solo informativo: si falla, se volverá a buscar al descargar.
            statusYtDlp.Text = string.Empty;
        }
    }

    private void ShowYtDlpVersion(YtDlpCommand command, string version)
    {
        bool hasFfmpeg = FfmpegLocator.IsAvailable(command);

        statusYtDlp.IsLink = !hasFfmpeg;
        statusYtDlp.Text = hasFfmpeg ? $"yt-dlp {version}" : "Falta ffmpeg · Instalar";
        UpdateStatusPill();
    }

    #endregion

    #region Menús

    private void MenuOpenFolder_Click(object sender, EventArgs e)
    {
        string folder = textBoxFolder.Text.Trim();

        if (!Directory.Exists(folder))
        {
            ShowResult("La carpeta de descargas todavía no existe.", Theme.Warning);
            return;
        }

        OpenWithShell(folder);
    }

    private void MenuHistory_Click(object sender, EventArgs e)
    {
        using (HistoryForm form = new HistoryForm(history, ShowInExplorer))
        {
            if (form.ShowDialog(this) != DialogResult.OK || isBusy)
            {
                return;
            }

            HistoryEntry entry = form.EntryToRepeat;
            radioButtonMp3.Checked = entry.Format == DownloadFormat.Mp3;
            radioButtonMp4.Checked = entry.Format != DownloadFormat.Mp3;

            if (entry.Format == DownloadFormat.Mp3)
            {
                audioQuality = entry.Quality;
            }
            else
            {
                videoQuality = entry.Quality;
            }

            textBoxUrl.Text = entry.Url;
            PopulateQualityOptions();
            _ = PreviewAsync(entry.Url);
        }
    }

    private void MenuTheme_Click(object sender, EventArgs e)
    {
        Palette previous = Theme.Current;
        settings.DarkMode = !settings.DarkMode;
        Theme.SetDark(settings.DarkMode);

        labelResult.ForeColor = Theme.Translate(labelResult.ForeColor, previous);
        queuePanel.RefreshColors();
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        Theme.Apply(this);
        statusLabel.ForeColor = Theme.Muted;
        statusYtDlp.ForeColor = Theme.Muted;
        statusYtDlp.LinkColor = Theme.Accent;

        // Luna y sol de Segoe MDL2 Assets, incluida en Windows 10 y 11.
        string action = Theme.IsDark ? "Cambiar a tema claro" : "Cambiar a tema oscuro";
        menuTheme.Text = Theme.IsDark ? "\uE708" : "\uE706";
        menuTheme.ToolTipText = action;
        menuTheme.AccessibleName = action;

        if (queue != null)
        {
            UpdateStatusPill();
        }
    }

    private void MenuExit_Click(object sender, EventArgs e)
    {
        Close();
    }

    private void MenuSupportedSites_Click(object sender, EventArgs e)
    {
        OpenWithShell(SupportedSitesUrl);
    }

    private void MenuProjectPage_Click(object sender, EventArgs e)
    {
        OpenWithShell(ProjectUrl);
    }

    private async void MenuCheckUpdates_Click(object sender, EventArgs e)
    {
        menuCheckUpdates.Enabled = false;

        try
        {
            AppRelease newer = await UpdateChecker.FindNewerAsync(typeof(MainForm).Assembly.GetName().Version);

            if (newer == null)
            {
                ShowInfo($"Ya tienes la última versión de MediaGrab ({AppVersion}).", "Buscar actualizaciones");
            }
            else
            {
                availableUpdate = newer;
                await OfferUpdateAsync(newer);
            }
        }
        catch (HttpRequestException ex)
        {
            ShowWarning($"No se pudo comprobar si hay actualizaciones.\n\n{ex.Message}", "Buscar actualizaciones");
        }
        finally
        {
            menuCheckUpdates.Enabled = true;
        }
    }

    private async Task CheckUpdatesOnStartupAsync()
    {
        // Una fecha futura (reloj cambiado) no debe desactivar la comprobación.
        bool checkedToday = settings.LastUpdateCheck <= DateTime.UtcNow && DateTime.UtcNow - settings.LastUpdateCheck < TimeSpan.FromDays(1);

        if (!menuAutoCheckUpdates.Checked || checkedToday)
        {
            return;
        }

        try
        {
            AppRelease newer = await UpdateChecker.FindNewerAsync(typeof(MainForm).Assembly.GetName().Version);
            settings.LastUpdateCheck = DateTime.UtcNow;

            if (newer != null && !IsDisposed)
            {
                availableUpdate = newer;

                if (!isBusy && resultAction == ResultAction.None)
                {
                    ShowUpdateAvailable();
                }
            }
        }
        catch (HttpRequestException)
        {
            // Sin conexión no se avisa: se volverá a comprobar en el próximo inicio.
        }
    }

    private void ShowUpdateAvailable()
    {
        ShowResult($"Hay una versión nueva de MediaGrab: {availableUpdate.Version}.", Theme.Accent, ResultAction.UpdateApp);
    }

    /// <summary>Propone instalar la versión nueva o, si esta copia no se puede sustituir sola, abrir su página.</summary>
    private async Task OfferUpdateAsync(AppRelease release)
    {
        const string caption = "Actualizar MediaGrab";
        string news = $"Hay una versión nueva de MediaGrab: {release.Version} (tienes la {AppVersion}).\n\n";

        InstallKind kind = AppUpdater.DetectInstallKind(Environment.ProcessPath);
        ReleaseAsset asset = AppUpdater.SelectAsset(release, kind, RuntimeInformation.ProcessArchitecture);

        if (asset == null)
        {
            if (Confirm(news + "¿Quieres abrir la página de descarga?", caption))
            {
                OpenWithShell(LatestReleaseUrl);
            }

            return;
        }

        // Actualizar cierra la app, y la cola no se conserva.
        if (isBusy || queue.IsRunning)
        {
            ShowInfo(news + "Podrás actualizar cuando terminen las descargas en curso.", caption);
            return;
        }

        if (!Confirm(news + "¿Quieres actualizar ahora? MediaGrab se cerrará y se volverá a abrir.", caption))
        {
            return;
        }

        CancelPreview();

        using (operationCancellation = new CancellationTokenSource())
        {
            CancellationToken token = operationCancellation.Token;
            await RunBusyAsync($"Descargando MediaGrab {release.Version}...", () => UpdateAppAsync(release, asset, kind, token));
            operationCancellation = null;
        }

        if (!closeWhenIdle)
        {
            // Cancelada o fallida: se deja a mano para volver a intentarlo.
            ShowUpdateAvailable();
        }

        CloseIfRequested();
    }

    private async Task<string> UpdateAppAsync(AppRelease release, ReleaseAsset asset, InstallKind kind, CancellationToken cancellationToken)
    {
        Progress<int> progress = new(percent =>
        {
            // Progress<T> avisa de forma asíncrona: se ignora lo que llegue tarde.
            if (isBusy && percent >= 0 && !cancellationToken.IsCancellationRequested)
            {
                SetProgressValue(percent);
                SetStatus($"Descargando MediaGrab {release.Version}... {percent} % · Esc para cancelar");
            }
        });

        try
        {
            string file = await AppUpdater.DownloadAsync(asset, progress, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            AppUpdater.Launch(file, kind, Environment.ProcessPath);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException
            or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            ShowError(ex.Message, "No se pudo actualizar MediaGrab");
            return "No se pudo actualizar MediaGrab.";
        }

        closeWhenIdle = true;
        return "Reiniciando MediaGrab...";
    }

    private void MenuLicenses_Click(object sender, EventArgs e)
    {
        using LicensesForm form = new();
        form.ShowDialog(this);
    }

    private void MenuAbout_Click(object sender, EventArgs e)
    {
        ShowInfo(
            $"MediaGrab {AppVersion}\r\n\r\n" +
            "Descarga vídeo y audio desde cualquier URL compatible con yt-dlp.\r\n" +
            "Usa yt-dlp y ffmpeg, proyectos libres e independientes.\r\n\r\n" +
            $"{RuntimeInformation.FrameworkDescription} · {RuntimeInformation.ProcessArchitecture}\r\n" +
            "© 2026 Francisco · Licencia MIT",
            "Acerca de MediaGrab");
    }

    #endregion

    #region Estado de la interfaz

    /// <summary>
    /// Ejecuta una operación con la interfaz bloqueada. La operación devuelve el texto
    /// que quedará en la barra de estado al terminar.
    /// </summary>
    private async Task RunBusyAsync(string status, Func<Task<string>> operation)
    {
        SetBusy(true, status);
        string finalStatus = "Listo";

        try
        {
            finalStatus = await operation();
        }
        catch (OperationCanceledException)
        {
            // Cancelada por el usuario: no hay nada que explicar.
        }
        catch (Exception ex)
        {
            finalStatus = "Error inesperado.";
            ShowError(ex.Message, "Error inesperado");
        }
        finally
        {
            SetBusy(false);
            SetStatus(finalStatus);
            StartQueue();
        }
    }

    private void SetBusy(bool busy, string status = null)
    {
        isBusy = busy;

        foreach (Control control in new Control[]
        {
            textBoxUrl, buttonPaste, previewPanel, textBoxFolder, buttonBrowseFolder,
            radioButtonMp4, radioButtonMp3, comboBoxQuality, advancedPanel, buttonDownload
        })
        {
            control.Enabled = !busy;
        }

        UpdateMenus();
        RefreshProgress();

        if (busy)
        {
            ClearResult();
            SetStatus(status);
        }
    }

    /// <summary>yt-dlp no se puede instalar ni actualizar mientras se está usando.</summary>
    private void UpdateMenus()
    {
        bool available = !isBusy && !queue.IsRunning && queue.Items.All(item => item.State != QueueItemState.Pending);
        menuCheckYtDlp.Enabled = available;
        menuUpdateYtDlp.Enabled = available;
    }

    /// <summary>Refleja en la barra y en el texto de estado la descarga en curso, si la hay.</summary>
    private void RefreshProgress()
    {
        QueueItem current = queue.Current;
        UpdateStatusPill();

        if (current == null && !isBusy)
        {
            ResetProgress();
        }
        else if (current == null || current.Percent < 0)
        {
            ShowIndeterminateProgress();
        }
        else
        {
            SetProgressValue(current.Percent);
        }

        if (current != null)
        {
            int pending = queue.Items.Count(item => item.State == QueueItemState.Pending);
            SetStatus(pending == 0 ? current.Status : $"{current.Status} · {pending} en espera");
        }
    }

    /// <summary>Resumen de lo que hace la aplicación, a la derecha de la barra de menú.</summary>
    private void UpdateStatusPill()
    {
        // La barra de estado solo muestra un enlace cuando falta yt-dlp o ffmpeg.
        (string text, Color color) = queue.Current != null ? ("Descargando", Theme.Accent)
            : isBusy ? ("Trabajando", Theme.Accent)
            : statusYtDlp.IsLink ? ("Falta un componente", Theme.Warning)
            : ("Listo", Theme.Success);

        statusPill.Text = text;
        statusPill.ForeColor = color;
    }

    /// <summary>Animación de espera hasta que yt-dlp informe del primer porcentaje real.</summary>
    private void ShowIndeterminateProgress()
    {
        progressBar.Indeterminate = true;
        TaskbarProgress.SetState(Handle, TaskbarProgressState.Indeterminate);
    }

    private void SetProgressValue(int percent)
    {
        progressBar.Indeterminate = false;
        progressBar.Value = percent;
        TaskbarProgress.SetState(Handle, TaskbarProgressState.Normal);
        TaskbarProgress.SetValue(Handle, progressBar.Value, ThemedProgressBar.Maximum);
    }

    private void ResetProgress()
    {
        progressBar.Indeterminate = false;
        progressBar.Value = 0;
        TaskbarProgress.SetState(Handle, TaskbarProgressState.None);
    }

    private void SetStatus(string status)
    {
        statusLabel.Text = string.IsNullOrEmpty(status) ? "Listo" : status;
    }

    /// <summary>
    /// Muestra un mensaje bajo la barra de progreso, con un enlace opcional para actuar sobre él.
    /// </summary>
    private void ShowResult(string text, Color color, ResultAction action = ResultAction.None, string filePath = null, string details = null)
    {
        labelResult.Text = text;
        labelResult.ForeColor = color;
        toolTip.SetToolTip(labelResult, text);

        resultAction = action;
        resultFilePath = filePath;
        resultDetails = details;

        linkResultAction.Text = action == ResultAction.ShowFile ? "Mostrar en la carpeta"
            : action == ResultAction.ShowDetails ? "Ver detalles"
            : action == ResultAction.UpdateApp ? "Actualizar"
            : string.Empty;
        linkResultAction.Visible = action != ResultAction.None;
    }

    private void ClearResult()
    {
        ShowResult(string.Empty, Theme.Text);
    }

    private void FlashIfInactive()
    {
        if (ActiveForm != this)
        {
            NativeMethods.FlashUntilActive(this);
        }
    }

    private void CloseIfRequested()
    {
        if (closeWhenIdle && !isBusy && !queue.IsRunning)
        {
            BeginInvoke(new Action(Close));
        }
    }

    #endregion

    #region Utilidades

    private static string TryGetClipboardText()
    {
        try
        {
            return Clipboard.ContainsText() ? Clipboard.GetText().Trim() : null;
        }
        catch (ExternalException)
        {
            // Otro programa tiene el portapapeles bloqueado en este momento.
            return null;
        }
    }

    private static string GetDroppedText(IDataObject data)
    {
        string text = data.GetDataPresent(DataFormats.UnicodeText)
            ? data.GetData(DataFormats.UnicodeText) as string
            : null;

        // Al arrastrar un enlace, algunos navegadores incluyen el título en una segunda línea:
        // WebLinks.Extract se queda solo con los enlaces.
        return text;
    }

    private void ShowInExplorer(string path)
    {
        if (File.Exists(path))
        {
            StartProcess("explorer.exe", $"/select,\"{path}\"");
        }
        else if (Directory.Exists(path))
        {
            OpenWithShell(path);
        }
        else
        {
            ShowResult("El archivo ya no está en la carpeta de descargas.", Theme.Warning);
        }
    }

    private void OpenWithShell(string target)
    {
        StartProcess(target, null);
    }

    private void StartProcess(string fileName, string arguments)
    {
        try
        {
            using (Process.Start(new ProcessStartInfo(fileName, arguments ?? string.Empty) { UseShellExecute = true }))
            {
            }
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is FileNotFoundException)
        {
            ShowError($"No se pudo abrir:\n{fileName}\n\n{ex.Message}", AppTitle);
        }
    }

    #endregion

    #region Preferencias

    private void LoadSettings()
    {
        textBoxFolder.Text = string.IsNullOrWhiteSpace(settings.DownloadFolder)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")
            : settings.DownloadFolder;

        radioButtonMp3.Checked = settings.DownloadFormat == DownloadFormat.Mp3;
        radioButtonMp4.Checked = settings.DownloadFormat != DownloadFormat.Mp3;
        videoQuality = settings.VideoQuality;
        audioQuality = settings.AudioQuality;
        advancedPanel.LoadFrom(settings);
        menuAutoCheckUpdates.Checked = settings.CheckUpdatesOnStartup;
    }

    private void SaveSettings()
    {
        string folder = textBoxFolder.Text.Trim();

        if (folder.Length > 0)
        {
            settings.DownloadFolder = folder;
        }

        settings.DownloadFormat = SelectedFormat;
        settings.VideoQuality = videoQuality;
        settings.AudioQuality = audioQuality;
        settings.CheckUpdatesOnStartup = menuAutoCheckUpdates.Checked;
        advancedPanel.SaveTo(settings);
        settings.Save();
    }

    #endregion

    #region Mensajes

    private void ShowInfo(string message, string caption)
    {
        MessageBox.Show(this, message, caption, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowWarning(string message, string caption)
    {
        MessageBox.Show(this, message, caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void ShowError(string message, string caption)
    {
        MessageBox.Show(this, message, caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private bool Confirm(string message, string caption)
    {
        return MessageBox.Show(this, message, caption, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    #endregion
}
