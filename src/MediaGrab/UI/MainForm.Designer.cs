namespace MediaGrab.UI;

partial class MainForm
{
    /// <summary>
    /// Variable del diseñador necesaria.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    /// Limpiar los recursos que se estén usando.
    /// </summary>
    /// <param name="disposing">true si los recursos administrados se deben desechar; false en caso contrario.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
            previewCancellation?.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Código generado por el Diseñador de Windows Forms

    /// <summary>
    /// Método necesario para admitir el Diseñador. No se puede modificar
    /// el contenido de este método con el editor de código.
    /// </summary>
    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
        this.menuStrip = new System.Windows.Forms.MenuStrip();
        this.menuFile = new System.Windows.Forms.ToolStripMenuItem();
        this.menuOpenFolder = new System.Windows.Forms.ToolStripMenuItem();
        this.menuHistory = new System.Windows.Forms.ToolStripMenuItem();
        this.menuFileSeparator = new System.Windows.Forms.ToolStripSeparator();
        this.menuExit = new System.Windows.Forms.ToolStripMenuItem();
        this.menuTools = new System.Windows.Forms.ToolStripMenuItem();
        this.menuCheckYtDlp = new System.Windows.Forms.ToolStripMenuItem();
        this.menuUpdateYtDlp = new System.Windows.Forms.ToolStripMenuItem();
        this.menuHelp = new System.Windows.Forms.ToolStripMenuItem();
        this.menuSupportedSites = new System.Windows.Forms.ToolStripMenuItem();
        this.menuProjectPage = new System.Windows.Forms.ToolStripMenuItem();
        this.menuCheckUpdates = new System.Windows.Forms.ToolStripMenuItem();
        this.menuAutoCheckUpdates = new System.Windows.Forms.ToolStripMenuItem();
        this.menuHelpSeparator = new System.Windows.Forms.ToolStripSeparator();
        this.menuLicenses = new System.Windows.Forms.ToolStripMenuItem();
        this.menuAbout = new System.Windows.Forms.ToolStripMenuItem();
        this.menuTheme = new System.Windows.Forms.ToolStripMenuItem();
        this.layout = new System.Windows.Forms.TableLayoutPanel();
        this.labelUrl = new System.Windows.Forms.Label();
        this.textBoxUrl = new MediaGrab.UI.PromptTextBox();
        this.buttonPaste = new MediaGrab.UI.ThemedButton();
        this.previewPanel = new MediaGrab.UI.PreviewPanel();
        this.labelFolder = new System.Windows.Forms.Label();
        this.textBoxFolder = new MediaGrab.UI.PromptTextBox();
        this.buttonBrowseFolder = new MediaGrab.UI.ThemedButton();
        this.optionsLayout = new System.Windows.Forms.TableLayoutPanel();
        this.labelFormat = new System.Windows.Forms.Label();
        this.radioButtonMp4 = new MediaGrab.UI.ThemedRadioButton();
        this.radioButtonMp3 = new MediaGrab.UI.ThemedRadioButton();
        this.labelQuality = new System.Windows.Forms.Label();
        this.comboBoxQuality = new MediaGrab.UI.ThemedComboBox();
        this.buttonAdvanced = new MediaGrab.UI.ThemedButton();
        this.advancedPanel = new MediaGrab.UI.AdvancedOptionsPanel();
        this.buttonDownload = new MediaGrab.UI.ThemedButton();
        this.progressBar = new MediaGrab.UI.ThemedProgressBar();
        this.resultLayout = new System.Windows.Forms.TableLayoutPanel();
        this.labelResult = new System.Windows.Forms.Label();
        this.linkResultAction = new System.Windows.Forms.LinkLabel();
        this.queuePanel = new MediaGrab.UI.QueuePanel();
        this.statusStrip = new System.Windows.Forms.StatusStrip();
        this.statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
        this.statusYtDlp = new System.Windows.Forms.ToolStripStatusLabel();
        this.toolTip = new MediaGrab.UI.ThemedToolTip(this.components);
        this.downloadCard = new MediaGrab.UI.Card();
        this.downloadLayout = new System.Windows.Forms.TableLayoutPanel();
        this.urlFrame = new MediaGrab.UI.FieldFrame();
        this.folderFrame = new MediaGrab.UI.FieldFrame();
        this.queueHost = new System.Windows.Forms.Panel();
        this.queueCard = new MediaGrab.UI.Card();
        this.statusPill = new MediaGrab.UI.StatusPill();
        this.menuStrip.SuspendLayout();
        this.layout.SuspendLayout();
        this.downloadCard.SuspendLayout();
        this.downloadLayout.SuspendLayout();
        this.queueHost.SuspendLayout();
        this.queueCard.SuspendLayout();
        this.optionsLayout.SuspendLayout();
        this.resultLayout.SuspendLayout();
        this.statusStrip.SuspendLayout();
        this.SuspendLayout();
        //
        // menuStrip
        //
        this.menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
        this.menuFile,
        this.menuTools,
        this.menuHelp,
        this.menuTheme,
        this.statusPill});
        this.menuStrip.Location = new System.Drawing.Point(0, 0);
        this.menuStrip.Name = "menuStrip";
        this.menuStrip.Padding = new System.Windows.Forms.Padding(8, 3, 8, 3);
        this.menuStrip.ShowItemToolTips = true;
        this.menuStrip.Size = new System.Drawing.Size(600, 24);
        this.menuStrip.TabIndex = 0;
        //
        // menuFile
        //
        this.menuFile.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
        this.menuOpenFolder,
        this.menuHistory,
        this.menuFileSeparator,
        this.menuExit});
        this.menuFile.Name = "menuFile";
        this.menuFile.Text = "&Archivo";
        //
        // menuOpenFolder
        //
        this.menuOpenFolder.Name = "menuOpenFolder";
        this.menuOpenFolder.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.E)));
        this.menuOpenFolder.Text = "Abrir carpeta de &descargas";
        this.menuOpenFolder.Click += new System.EventHandler(this.MenuOpenFolder_Click);
        //
        // menuHistory
        //
        this.menuHistory.Name = "menuHistory";
        this.menuHistory.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.H)));
        this.menuHistory.Text = "&Historial...";
        this.menuHistory.Click += new System.EventHandler(this.MenuHistory_Click);
        //
        // menuFileSeparator
        //
        this.menuFileSeparator.Name = "menuFileSeparator";
        //
        // menuExit
        //
        this.menuExit.Name = "menuExit";
        this.menuExit.ShortcutKeyDisplayString = "Alt+F4";
        this.menuExit.Text = "&Salir";
        this.menuExit.Click += new System.EventHandler(this.MenuExit_Click);
        //
        // menuTools
        //
        this.menuTools.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
        this.menuCheckYtDlp,
        this.menuUpdateYtDlp});
        this.menuTools.Name = "menuTools";
        this.menuTools.Text = "&Herramientas";
        //
        // menuCheckYtDlp
        //
        this.menuCheckYtDlp.Name = "menuCheckYtDlp";
        this.menuCheckYtDlp.Text = "&Comprobar yt-dlp";
        this.menuCheckYtDlp.Click += new System.EventHandler(this.MenuCheckYtDlp_Click);
        //
        // menuUpdateYtDlp
        //
        this.menuUpdateYtDlp.Name = "menuUpdateYtDlp";
        this.menuUpdateYtDlp.Text = "&Actualizar yt-dlp";
        this.menuUpdateYtDlp.Click += new System.EventHandler(this.MenuUpdateYtDlp_Click);
        //
        // menuHelp
        //
        this.menuHelp.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
        this.menuSupportedSites,
        this.menuProjectPage,
        this.menuCheckUpdates,
        this.menuAutoCheckUpdates,
        this.menuHelpSeparator,
        this.menuLicenses,
        this.menuAbout});
        this.menuHelp.Name = "menuHelp";
        this.menuHelp.Text = "A&yuda";
        //
        // menuSupportedSites
        //
        this.menuSupportedSites.Name = "menuSupportedSites";
        this.menuSupportedSites.Text = "&Sitios compatibles";
        this.menuSupportedSites.Click += new System.EventHandler(this.MenuSupportedSites_Click);
        //
        // menuProjectPage
        //
        this.menuProjectPage.Name = "menuProjectPage";
        this.menuProjectPage.Text = "&Página del proyecto";
        this.menuProjectPage.Click += new System.EventHandler(this.MenuProjectPage_Click);
        //
        // menuCheckUpdates
        //
        this.menuCheckUpdates.Name = "menuCheckUpdates";
        this.menuCheckUpdates.Text = "&Buscar actualizaciones";
        this.menuCheckUpdates.Click += new System.EventHandler(this.MenuCheckUpdates_Click);
        //
        // menuAutoCheckUpdates
        //
        this.menuAutoCheckUpdates.CheckOnClick = true;
        this.menuAutoCheckUpdates.Name = "menuAutoCheckUpdates";
        this.menuAutoCheckUpdates.Text = "Buscar actualizaciones al &iniciar";
        //
        // menuHelpSeparator
        //
        this.menuHelpSeparator.Name = "menuHelpSeparator";
        //
        // menuLicenses
        //
        this.menuLicenses.Name = "menuLicenses";
        this.menuLicenses.Text = "&Licencias...";
        this.menuLicenses.Click += new System.EventHandler(this.MenuLicenses_Click);
        //
        // menuAbout
        //
        this.menuAbout.Name = "menuAbout";
        this.menuAbout.Text = "&Acerca de MediaGrab";
        this.menuAbout.Click += new System.EventHandler(this.MenuAbout_Click);
        //
        // menuTheme
        //
        this.menuTheme.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
        this.menuTheme.Font = new System.Drawing.Font("Segoe MDL2 Assets", 12F);
        this.menuTheme.Name = "menuTheme";
        this.menuTheme.Padding = new System.Windows.Forms.Padding(7, 5, 7, 5);
        this.menuTheme.Click += new System.EventHandler(this.MenuTheme_Click);
        //
        // statusPill
        //
        this.statusPill.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
        this.statusPill.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
        this.statusPill.Margin = new System.Windows.Forms.Padding(0, 4, 6, 4);
        this.statusPill.Name = "statusPill";
        this.statusPill.Text = "Listo";
        //
        // layout
        //
        this.layout.AutoSize = true;
        this.layout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.layout.ColumnCount = 1;
        this.layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this.layout.Controls.Add(this.downloadCard, 0, 0);
        this.layout.Dock = System.Windows.Forms.DockStyle.Top;
        this.layout.Name = "layout";
        this.layout.Padding = new System.Windows.Forms.Padding(12, 6, 12, 10);
        this.layout.RowCount = 1;
        this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this.layout.TabIndex = 1;
        //
        // downloadCard
        //
        this.downloadCard.AutoSize = true;
        this.downloadCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.downloadCard.Controls.Add(this.downloadLayout);
        this.downloadCard.Dock = System.Windows.Forms.DockStyle.Fill;
        this.downloadCard.Margin = new System.Windows.Forms.Padding(0);
        this.downloadCard.Name = "downloadCard";
        this.downloadCard.Padding = new System.Windows.Forms.Padding(11, 16, 11, 6);
        this.downloadCard.TabIndex = 0;
        this.downloadCard.TabStop = false;
        this.downloadCard.Text = "Nueva descarga";
        //
        // downloadLayout
        //
        this.downloadLayout.AutoSize = true;
        this.downloadLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.downloadLayout.ColumnCount = 3;
        this.downloadLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
        this.downloadLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this.downloadLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
        this.downloadLayout.Controls.Add(this.labelUrl, 0, 0);
        this.downloadLayout.Controls.Add(this.urlFrame, 1, 0);
        this.downloadLayout.Controls.Add(this.buttonPaste, 2, 0);
        this.downloadLayout.Controls.Add(this.previewPanel, 1, 1);
        this.downloadLayout.Controls.Add(this.labelFolder, 0, 2);
        this.downloadLayout.Controls.Add(this.folderFrame, 1, 2);
        this.downloadLayout.Controls.Add(this.buttonBrowseFolder, 2, 2);
        this.downloadLayout.Controls.Add(this.labelFormat, 0, 3);
        this.downloadLayout.Controls.Add(this.optionsLayout, 1, 3);
        this.downloadLayout.Controls.Add(this.advancedPanel, 0, 4);
        this.downloadLayout.Controls.Add(this.buttonDownload, 0, 5);
        this.downloadLayout.Controls.Add(this.progressBar, 0, 6);
        this.downloadLayout.Controls.Add(this.resultLayout, 0, 7);
        this.downloadLayout.Dock = System.Windows.Forms.DockStyle.Fill;
        this.downloadLayout.Name = "downloadLayout";
        this.downloadLayout.RowCount = 8;
        this.downloadLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this.downloadLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this.downloadLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this.downloadLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this.downloadLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this.downloadLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this.downloadLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this.downloadLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this.downloadLayout.TabIndex = 0;
        //
        // labelUrl
        //
        this.labelUrl.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.labelUrl.AutoSize = true;
        this.labelUrl.Name = "labelUrl";
        this.labelUrl.TabIndex = 0;
        this.labelUrl.Text = "Enlace";
        //
        // urlFrame
        //
        this.urlFrame.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
        this.urlFrame.Controls.Add(this.textBoxUrl);
        this.urlFrame.Name = "urlFrame";
        this.urlFrame.Size = new System.Drawing.Size(459, 30);
        this.urlFrame.TabIndex = 1;
        //
        // textBoxUrl
        //
        this.textBoxUrl.AllowDrop = true;
        this.textBoxUrl.AccessibleName = "Enlace";
        this.textBoxUrl.Name = "textBoxUrl";
        this.textBoxUrl.Prompt = "Pega o arrastra aquí un enlace (https://...)";
        this.textBoxUrl.Size = new System.Drawing.Size(459, 23);
        this.textBoxUrl.TabIndex = 0;
        this.textBoxUrl.TextChanged += new System.EventHandler(this.TextBoxUrl_TextChanged);
        this.textBoxUrl.DragDrop += new System.Windows.Forms.DragEventHandler(this.Url_DragDrop);
        this.textBoxUrl.DragEnter += new System.Windows.Forms.DragEventHandler(this.Url_DragEnter);
        //
        // buttonPaste
        //
        this.buttonPaste.Anchor = System.Windows.Forms.AnchorStyles.None;
        this.buttonPaste.Location = new System.Drawing.Point(481, 31);
        this.buttonPaste.Name = "buttonPaste";
        this.buttonPaste.Size = new System.Drawing.Size(100, 30);
        this.buttonPaste.TabIndex = 2;
        this.buttonPaste.Text = "Pegar";
        this.toolTip.SetToolTip(this.buttonPaste, "Pegar uno o varios enlaces copiados (Ctrl+V)");
        this.buttonPaste.Click += new System.EventHandler(this.ButtonPaste_Click);
        //
        // previewPanel
        //
        this.downloadLayout.SetColumnSpan(this.previewPanel, 2);
        this.previewPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        this.previewPanel.Margin = new System.Windows.Forms.Padding(0, 6, 0, 6);
        this.previewPanel.Name = "previewPanel";
        this.previewPanel.TabIndex = 3;
        this.previewPanel.PreviewRequested += new System.EventHandler(this.PreviewPanel_PreviewRequested);
        //
        // labelFolder
        //
        this.labelFolder.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.labelFolder.AutoSize = true;
        this.labelFolder.Name = "labelFolder";
        this.labelFolder.TabIndex = 4;
        this.labelFolder.Text = "Guardar en";
        //
        // folderFrame
        //
        this.folderFrame.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
        this.folderFrame.Controls.Add(this.textBoxFolder);
        this.folderFrame.Name = "folderFrame";
        this.folderFrame.Size = new System.Drawing.Size(459, 30);
        this.folderFrame.TabIndex = 5;
        //
        // textBoxFolder
        //
        this.textBoxFolder.AccessibleName = "Guardar en";
        this.textBoxFolder.Name = "textBoxFolder";
        this.textBoxFolder.Prompt = "Carpeta donde se guardarán las descargas";
        this.textBoxFolder.Size = new System.Drawing.Size(459, 23);
        this.textBoxFolder.TabIndex = 0;
        //
        // buttonBrowseFolder
        //
        this.buttonBrowseFolder.Anchor = System.Windows.Forms.AnchorStyles.None;
        this.buttonBrowseFolder.Location = new System.Drawing.Point(481, 92);
        this.buttonBrowseFolder.Name = "buttonBrowseFolder";
        this.buttonBrowseFolder.Size = new System.Drawing.Size(100, 30);
        this.buttonBrowseFolder.TabIndex = 6;
        this.buttonBrowseFolder.Text = "Examinar...";
        this.toolTip.SetToolTip(this.buttonBrowseFolder, "Elegir la carpeta donde se guardan las descargas");
        this.buttonBrowseFolder.Click += new System.EventHandler(this.ButtonBrowseFolder_Click);
        //
        // optionsLayout
        //
        this.optionsLayout.AutoSize = true;
        this.optionsLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.optionsLayout.ColumnCount = 5;
        this.downloadLayout.SetColumnSpan(this.optionsLayout, 2);
        this.optionsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
        this.optionsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
        this.optionsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
        this.optionsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
        this.optionsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this.optionsLayout.Controls.Add(this.radioButtonMp4, 0, 0);
        this.optionsLayout.Controls.Add(this.radioButtonMp3, 1, 0);
        this.optionsLayout.Controls.Add(this.labelQuality, 2, 0);
        this.optionsLayout.Controls.Add(this.comboBoxQuality, 3, 0);
        this.optionsLayout.Controls.Add(this.buttonAdvanced, 4, 0);
        this.optionsLayout.Dock = System.Windows.Forms.DockStyle.Fill;
        this.optionsLayout.Location = new System.Drawing.Point(13, 132);
        this.optionsLayout.Margin = new System.Windows.Forms.Padding(0);
        this.optionsLayout.Name = "optionsLayout";
        this.optionsLayout.RowCount = 1;
        this.optionsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this.optionsLayout.Size = new System.Drawing.Size(574, 29);
        this.optionsLayout.TabIndex = 7;
        //
        // labelFormat
        //
        this.labelFormat.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.labelFormat.AutoSize = true;
        this.labelFormat.Name = "labelFormat";
        this.labelFormat.TabIndex = 0;
        this.labelFormat.Text = "Formato";
        //
        // radioButtonMp4
        //
        this.radioButtonMp4.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.radioButtonMp4.AutoSize = true;
        this.radioButtonMp4.Checked = true;
        this.radioButtonMp4.Location = new System.Drawing.Point(69, 5);
        this.radioButtonMp4.Name = "radioButtonMp4";
        this.radioButtonMp4.Size = new System.Drawing.Size(88, 19);
        this.radioButtonMp4.TabIndex = 1;
        this.radioButtonMp4.TabStop = true;
        this.radioButtonMp4.Text = "Vídeo (MP4)";
        this.toolTip.SetToolTip(this.radioButtonMp4, "Vídeo con audio");
        this.radioButtonMp4.CheckedChanged += new System.EventHandler(this.Format_CheckedChanged);
        //
        // radioButtonMp3
        //
        this.radioButtonMp3.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.radioButtonMp3.AutoSize = true;
        this.radioButtonMp3.Location = new System.Drawing.Point(163, 5);
        this.radioButtonMp3.Name = "radioButtonMp3";
        this.radioButtonMp3.Size = new System.Drawing.Size(89, 19);
        this.radioButtonMp3.TabIndex = 2;
        this.radioButtonMp3.Text = "Audio (MP3)";
        this.toolTip.SetToolTip(this.radioButtonMp3, "Solo el audio");
        this.radioButtonMp3.CheckedChanged += new System.EventHandler(this.Format_CheckedChanged);
        //
        // labelQuality
        //
        this.labelQuality.Anchor = System.Windows.Forms.AnchorStyles.Right;
        this.labelQuality.AutoSize = true;
        this.labelQuality.Margin = new System.Windows.Forms.Padding(12, 0, 3, 0);
        this.labelQuality.Name = "labelQuality";
        this.labelQuality.TabIndex = 3;
        this.labelQuality.Text = "Calidad";
        //
        // comboBoxQuality
        //
        this.comboBoxQuality.Anchor = System.Windows.Forms.AnchorStyles.Right;
        this.comboBoxQuality.FormattingEnabled = true;
        this.comboBoxQuality.Location = new System.Drawing.Point(441, 3);
        this.comboBoxQuality.AccessibleName = "Calidad";
        this.comboBoxQuality.Name = "comboBoxQuality";
        this.comboBoxQuality.Size = new System.Drawing.Size(130, 23);
        this.comboBoxQuality.TabIndex = 4;
        this.toolTip.SetToolTip(this.comboBoxQuality, "Resolución máxima del vídeo o bitrate del audio");
        //
        // buttonAdvanced
        //
        this.buttonAdvanced.Anchor = System.Windows.Forms.AnchorStyles.Right;
        this.buttonAdvanced.Arrow = MediaGrab.UI.ButtonArrow.Down;
        this.buttonAdvanced.Name = "buttonAdvanced";
        this.buttonAdvanced.Size = new System.Drawing.Size(140, 30);
        this.buttonAdvanced.TabIndex = 5;
        this.buttonAdvanced.Text = "Más opciones";
        this.buttonAdvanced.Click += new System.EventHandler(this.ButtonAdvanced_Click);
        //
        // advancedPanel
        //
        this.downloadLayout.SetColumnSpan(this.advancedPanel, 3);
        this.advancedPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        this.advancedPanel.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
        this.advancedPanel.Name = "advancedPanel";
        this.advancedPanel.TabIndex = 9;
        this.advancedPanel.Visible = false;
        //
        // buttonDownload
        //
        this.downloadLayout.SetColumnSpan(this.buttonDownload, 3);
        this.buttonDownload.Dock = System.Windows.Forms.DockStyle.Fill;
        this.buttonDownload.Font = new System.Drawing.Font("Segoe UI Semibold", 10F, System.Drawing.FontStyle.Bold);
        this.buttonDownload.Location = new System.Drawing.Point(16, 177);
        this.buttonDownload.Margin = new System.Windows.Forms.Padding(3, 8, 3, 3);
        this.buttonDownload.Primary = true;
        this.buttonDownload.Name = "buttonDownload";
        this.buttonDownload.Size = new System.Drawing.Size(568, 36);
        this.buttonDownload.TabIndex = 10;
        this.buttonDownload.Text = "Descargar";
        this.buttonDownload.Click += new System.EventHandler(this.ButtonDownload_Click);
        //
        // progressBar
        //
        this.downloadLayout.SetColumnSpan(this.progressBar, 3);
        this.progressBar.Dock = System.Windows.Forms.DockStyle.Fill;
        this.progressBar.Location = new System.Drawing.Point(16, 232);
        this.progressBar.Margin = new System.Windows.Forms.Padding(3, 7, 3, 3);
        this.progressBar.Name = "progressBar";
        this.progressBar.Size = new System.Drawing.Size(568, 6);
        this.progressBar.TabIndex = 11;
        //
        // resultLayout
        //
        this.resultLayout.AutoSize = true;
        this.resultLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.resultLayout.ColumnCount = 2;
        this.downloadLayout.SetColumnSpan(this.resultLayout, 3);
        this.resultLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this.resultLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
        this.resultLayout.Controls.Add(this.labelResult, 0, 0);
        this.resultLayout.Controls.Add(this.linkResultAction, 1, 0);
        this.resultLayout.Dock = System.Windows.Forms.DockStyle.Fill;
        this.resultLayout.Location = new System.Drawing.Point(13, 249);
        this.resultLayout.Margin = new System.Windows.Forms.Padding(0, 2, 0, 0);
        this.resultLayout.Name = "resultLayout";
        this.resultLayout.RowCount = 1;
        this.resultLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 22F));
        this.resultLayout.Size = new System.Drawing.Size(574, 22);
        this.resultLayout.TabIndex = 12;
        //
        // labelResult
        //
        this.labelResult.AutoEllipsis = true;
        this.labelResult.Dock = System.Windows.Forms.DockStyle.Fill;
        this.labelResult.Location = new System.Drawing.Point(3, 0);
        this.labelResult.Name = "labelResult";
        this.labelResult.Size = new System.Drawing.Size(568, 22);
        this.labelResult.TabIndex = 0;
        this.labelResult.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // linkResultAction
        //
        this.linkResultAction.Anchor = System.Windows.Forms.AnchorStyles.Right;
        this.linkResultAction.AutoSize = true;
        this.linkResultAction.Location = new System.Drawing.Point(574, 3);
        this.linkResultAction.Name = "linkResultAction";
        this.linkResultAction.Size = new System.Drawing.Size(0, 15);
        this.linkResultAction.TabIndex = 1;
        this.linkResultAction.Visible = false;
        this.linkResultAction.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.LinkResultAction_LinkClicked);
        //
        // queueHost
        //
        this.queueHost.Controls.Add(this.queueCard);
        this.queueHost.Dock = System.Windows.Forms.DockStyle.Fill;
        this.queueHost.Name = "queueHost";
        this.queueHost.Padding = new System.Windows.Forms.Padding(12, 0, 12, 10);
        this.queueHost.TabIndex = 2;
        //
        // queueCard
        //
        this.queueCard.Controls.Add(this.queuePanel);
        this.queueCard.Dock = System.Windows.Forms.DockStyle.Fill;
        this.queueCard.Name = "queueCard";
        this.queueCard.Padding = new System.Windows.Forms.Padding(11, 16, 11, 11);
        this.queueCard.TabIndex = 0;
        this.queueCard.TabStop = false;
        this.queueCard.Text = "Cola de descargas";
        //
        // queuePanel
        //
        this.queuePanel.Dock = System.Windows.Forms.DockStyle.Fill;
        this.queuePanel.Name = "queuePanel";
        this.queuePanel.TabIndex = 0;
        this.queuePanel.OpenRequested += new System.Action<MediaGrab.Services.QueueItem>(this.OpenQueueItem);
        this.queuePanel.RetryRequested += new System.Action(this.StartQueue);
        //
        // statusStrip
        //
        this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
        this.statusLabel,
        this.statusYtDlp});
        this.statusStrip.Location = new System.Drawing.Point(0, 304);
        this.statusStrip.Name = "statusStrip";
        this.statusStrip.RenderMode = System.Windows.Forms.ToolStripRenderMode.ManagerRenderMode;
        this.statusStrip.SizingGrip = false;
        this.statusStrip.Size = new System.Drawing.Size(600, 22);
        this.statusStrip.TabIndex = 3;
        //
        // statusLabel
        //
        this.statusLabel.Name = "statusLabel";
        this.statusLabel.Size = new System.Drawing.Size(469, 17);
        this.statusLabel.Spring = true;
        this.statusLabel.Text = "Listo";
        this.statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // statusYtDlp
        //
        this.statusYtDlp.Name = "statusYtDlp";
        this.statusYtDlp.Size = new System.Drawing.Size(116, 17);
        this.statusYtDlp.Text = "Buscando yt-dlp...";
        this.statusYtDlp.Click += new System.EventHandler(this.StatusYtDlp_Click);
        //
        // MainForm
        //
        this.AcceptButton = this.buttonDownload;
        this.AllowDrop = true;
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.ClientSize = new System.Drawing.Size(690, 620);
        this.Controls.Add(this.queueHost);
        this.Controls.Add(this.layout);
        this.Controls.Add(this.statusStrip);
        this.Controls.Add(this.menuStrip);
        this.Font = new System.Drawing.Font("Segoe UI", 9F);
        this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
        this.KeyPreview = true;
        this.MainMenuStrip = this.menuStrip;
        this.Name = "MainForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.Text = "MediaGrab";
        this.Activated += new System.EventHandler(this.MainForm_Activated);
        this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
        this.Load += new System.EventHandler(this.MainForm_Load);
        this.DragDrop += new System.Windows.Forms.DragEventHandler(this.Url_DragDrop);
        this.DragEnter += new System.Windows.Forms.DragEventHandler(this.Url_DragEnter);
        this.KeyDown += new System.Windows.Forms.KeyEventHandler(this.MainForm_KeyDown);
        this.menuStrip.ResumeLayout(false);
        this.menuStrip.PerformLayout();
        this.queueCard.ResumeLayout(false);
        this.queueHost.ResumeLayout(false);
        this.downloadLayout.ResumeLayout(false);
        this.downloadLayout.PerformLayout();
        this.downloadCard.ResumeLayout(false);
        this.downloadCard.PerformLayout();
        this.layout.ResumeLayout(false);
        this.layout.PerformLayout();
        this.optionsLayout.ResumeLayout(false);
        this.optionsLayout.PerformLayout();
        this.resultLayout.ResumeLayout(false);
        this.resultLayout.PerformLayout();
        this.statusStrip.ResumeLayout(false);
        this.statusStrip.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();

    }

    #endregion

    private System.Windows.Forms.MenuStrip menuStrip;
    private System.Windows.Forms.ToolStripMenuItem menuFile;
    private System.Windows.Forms.ToolStripMenuItem menuOpenFolder;
    private System.Windows.Forms.ToolStripMenuItem menuHistory;
    private System.Windows.Forms.ToolStripSeparator menuFileSeparator;
    private System.Windows.Forms.ToolStripMenuItem menuExit;
    private System.Windows.Forms.ToolStripMenuItem menuTools;
    private System.Windows.Forms.ToolStripMenuItem menuCheckYtDlp;
    private System.Windows.Forms.ToolStripMenuItem menuUpdateYtDlp;
    private System.Windows.Forms.ToolStripMenuItem menuHelp;
    private System.Windows.Forms.ToolStripMenuItem menuSupportedSites;
    private System.Windows.Forms.ToolStripMenuItem menuProjectPage;
    private System.Windows.Forms.ToolStripMenuItem menuCheckUpdates;
    private System.Windows.Forms.ToolStripMenuItem menuAutoCheckUpdates;
    private System.Windows.Forms.ToolStripSeparator menuHelpSeparator;
    private System.Windows.Forms.ToolStripMenuItem menuLicenses;
    private System.Windows.Forms.ToolStripMenuItem menuAbout;
    private System.Windows.Forms.ToolStripMenuItem menuTheme;
    private System.Windows.Forms.TableLayoutPanel layout;
    private System.Windows.Forms.Label labelUrl;
    private MediaGrab.UI.PromptTextBox textBoxUrl;
    private MediaGrab.UI.ThemedButton buttonPaste;
    private MediaGrab.UI.PreviewPanel previewPanel;
    private System.Windows.Forms.Label labelFolder;
    private MediaGrab.UI.PromptTextBox textBoxFolder;
    private MediaGrab.UI.ThemedButton buttonBrowseFolder;
    private System.Windows.Forms.TableLayoutPanel optionsLayout;
    private System.Windows.Forms.Label labelFormat;
    private MediaGrab.UI.ThemedRadioButton radioButtonMp4;
    private MediaGrab.UI.ThemedRadioButton radioButtonMp3;
    private System.Windows.Forms.Label labelQuality;
    private MediaGrab.UI.ThemedComboBox comboBoxQuality;
    private MediaGrab.UI.ThemedButton buttonAdvanced;
    private MediaGrab.UI.AdvancedOptionsPanel advancedPanel;
    private MediaGrab.UI.ThemedButton buttonDownload;
    private MediaGrab.UI.ThemedProgressBar progressBar;
    private System.Windows.Forms.TableLayoutPanel resultLayout;
    private System.Windows.Forms.Label labelResult;
    private System.Windows.Forms.LinkLabel linkResultAction;
    private MediaGrab.UI.QueuePanel queuePanel;
    private System.Windows.Forms.StatusStrip statusStrip;
    private System.Windows.Forms.ToolStripStatusLabel statusLabel;
    private System.Windows.Forms.ToolStripStatusLabel statusYtDlp;
    private MediaGrab.UI.ThemedToolTip toolTip;
    private MediaGrab.UI.Card downloadCard;
    private System.Windows.Forms.TableLayoutPanel downloadLayout;
    private MediaGrab.UI.FieldFrame urlFrame;
    private MediaGrab.UI.FieldFrame folderFrame;
    private System.Windows.Forms.Panel queueHost;
    private MediaGrab.UI.Card queueCard;
    private MediaGrab.UI.StatusPill statusPill;
}
