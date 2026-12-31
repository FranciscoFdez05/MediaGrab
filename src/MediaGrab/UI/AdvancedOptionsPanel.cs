using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MediaGrab.Infrastructure;
using MediaGrab.Models;

namespace MediaGrab.UI;

/// <summary>
/// Opciones menos habituales: compatibilidad, metadatos, subtítulos, cookies y fragmento.
/// </summary>
[DesignerCategory("Code")]
internal sealed class AdvancedOptionsPanel : TableLayoutPanel
{
    private sealed record Choice(string Text, string Value)
    {
        public override string ToString() => Text;
    }

    private readonly ThemedCheckBox compatible = new() { AutoSize = true, Text = "Máxima compatibilidad (H.264)" };
    private readonly ThemedCheckBox metadata = new() { AutoSize = true, Text = "Guardar metadatos y carátula" };
    private readonly ThemedComboBox subtitles = CreateCombo(
        new Choice("Sin subtítulos", ""),
        new Choice("Español", "es,es-419,es-ES"),
        new Choice("Inglés", "en,en-US,en-GB"),
        new Choice("Español e inglés", "es,es-419,es-ES,en,en-US,en-GB"),
        new Choice("Francés", "fr"),
        new Choice("Alemán", "de"),
        new Choice("Italiano", "it"),
        new Choice("Portugués", "pt,pt-BR,pt-PT"));
    private readonly ThemedComboBox cookies = CreateCombo(
        new Choice("No usar", ""),
        new Choice("Firefox", "firefox"),
        new Choice("Edge", "edge"),
        new Choice("Chrome", "chrome"),
        new Choice("Brave", "brave"),
        new Choice("Opera", "opera"),
        new Choice("Vivaldi", "vivaldi"));
    private readonly PromptTextBox start = new() { Prompt = "0:00" };
    private readonly PromptTextBox end = new() { Prompt = "final" };
    private readonly ThemedToolTip toolTip = new();

    private DownloadFormat format;

    public AdvancedOptionsPanel()
    {
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        ColumnCount = 4;
        RowCount = 3;
        ColumnStyles.Add(new ColumnStyle());
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        ColumnStyles.Add(new ColumnStyle());
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

        Controls.Add(compatible, 0, 0);
        SetColumnSpan(compatible, 2);
        Controls.Add(metadata, 2, 0);
        SetColumnSpan(metadata, 2);

        Controls.Add(CreateLabel("Subtítulos"), 0, 1);
        Controls.Add(subtitles, 1, 1);
        Controls.Add(CreateLabel("Cookies de"), 2, 1);
        Controls.Add(cookies, 3, 1);

        FlowLayoutPanel section = new()
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = Padding.Empty
        };
        section.Controls.AddRange([CreateFrame(start), CreateLabel("hasta"), CreateFrame(end)]);
        Controls.Add(CreateLabel("Fragmento desde"), 0, 2);
        Controls.Add(section, 1, 2);
        SetColumnSpan(section, 3);

        start.AccessibleName = "Inicio del fragmento";
        end.AccessibleName = "Fin del fragmento";
        toolTip.SetToolTip(compatible, "Prefiere H.264 y AAC, que abren casi todos los televisores y reproductores.\nEn algunos sitios limita la resolución a 1080p.");
        toolTip.SetToolTip(metadata, "Título, autor y capítulos. La carátula se añade a los MP3.");
        toolTip.SetToolTip(subtitles, "Se incluyen en el MP4 y se guardan también como .srt. No disponibles al descargar un fragmento.");
        toolTip.SetToolTip(cookies, "Para vídeos privados o con restricción de edad: usa la sesión iniciada en ese navegador.\nFirefox es el más fiable; Windows suele bloquear las de Chrome y Edge.");
        toolTip.SetToolTip(start, "Por ejemplo 1:30. Vacío: desde el principio.");
        toolTip.SetToolTip(end, "Por ejemplo 2:45. Vacío: hasta el final.");

        start.TextChanged += (_, _) => UpdateAvailability();
        end.TextChanged += (_, _) => UpdateAvailability();
    }

    public string CookiesBrowser => Selected(cookies);

    public void SetFormat(DownloadFormat value)
    {
        format = value;
        UpdateAvailability();
    }

    public void LoadFrom(AppSettings settings)
    {
        compatible.Checked = settings.PreferCompatible;
        metadata.Checked = settings.EmbedMetadata;
        Select(subtitles, settings.SubtitleLanguages);
        Select(cookies, settings.CookiesBrowser);
    }

    public void SaveTo(AppSettings settings)
    {
        settings.PreferCompatible = compatible.Checked;
        settings.EmbedMetadata = metadata.Checked;
        settings.SubtitleLanguages = Selected(subtitles);
        settings.CookiesBrowser = Selected(cookies);
    }

    /// <summary>Añade las opciones a la petición. Devuelve false, con el motivo, si el fragmento no es válido.</summary>
    public bool TryApply(DownloadRequest request, out DownloadRequest result, out string error)
    {
        result = request;

        if (!TimeSection.TryCreate(start.Text, end.Text, out TimeSection section, out error))
        {
            return false;
        }

        result = request with
        {
            PreferCompatible = compatible.Checked,
            EmbedMetadata = metadata.Checked,
            SubtitleLanguages = Selected(subtitles),
            CookiesBrowser = Selected(cookies),
            Section = section
        };
        return true;
    }

    /// <summary>El fragmento es propio de cada vídeo: se borra para no recortar por error el siguiente.</summary>
    public void ClearSection()
    {
        start.Clear();
        end.Clear();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    private void UpdateAvailability()
    {
        bool video = format == DownloadFormat.Mp4;
        compatible.Enabled = video;
        subtitles.Enabled = video && string.IsNullOrWhiteSpace(start.Text) && string.IsNullOrWhiteSpace(end.Text);
    }

    private static ThemedLabel CreateLabel(string text)
    {
        return new ThemedLabel { AutoSize = true, Text = text, Anchor = AnchorStyles.Left, Margin = new Padding(3, 0, 6, 0) };
    }

    private static FieldFrame CreateFrame(TextBox field)
    {
        FieldFrame frame = new() { Size = new Size(76, 30) };
        frame.Controls.Add(field);
        return frame;
    }

    private static ThemedComboBox CreateCombo(params Choice[] choices)
    {
        ThemedComboBox combo = new() { Dock = DockStyle.Fill, Margin = new Padding(3) };
        combo.Items.AddRange(choices);
        combo.SelectedIndex = 0;
        return combo;
    }

    private static string Selected(ComboBox combo) => ((Choice)combo.SelectedItem).Value;

    private static void Select(ComboBox combo, string value)
    {
        combo.SelectedItem = combo.Items.Cast<Choice>().FirstOrDefault(choice => choice.Value == value) ?? combo.Items[0];
    }
}
