using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace MediaGrab.UI;

/// <summary>
/// Licencia de MediaGrab y avisos de los componentes que van dentro del ejecutable.
/// </summary>
[DesignerCategory("Code")]
internal sealed class LicensesForm : Form
{
    public LicensesForm()
    {
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9F);
        Text = "Licencias";
        ClientSize = new Size(680, 460);
        MinimumSize = new Size(420, 260);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ShowIcon = false;
        MinimizeBox = false;
        Padding = new Padding(12);

        TextBox text = new()
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            ScrollBars = ScrollBars.Vertical,
            MaxLength = 0,
            Font = new Font("Consolas", 9F),
            AccessibleName = "Textos de las licencias",
            Text = Read("LICENSE") + "\r\n\r\n" + Read("THIRD-PARTY-NOTICES.txt")
        };
        text.Select(0, 0);
        Controls.Add(text);
        Theme.Apply(this);
    }

    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            Close();
            return true;
        }

        return base.ProcessDialogKey(keyData);
    }

    private static string Read(string resource)
    {
        using StreamReader reader = new(Assembly.GetExecutingAssembly().GetManifestResourceStream(resource));
        return reader.ReadToEnd().ReplaceLineEndings("\r\n");
    }
}
