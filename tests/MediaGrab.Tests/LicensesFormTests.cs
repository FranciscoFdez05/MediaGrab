using System.Linq;
using System.Windows.Forms;
using MediaGrab.UI;
using Xunit;

namespace MediaGrab.Tests;

public class LicensesFormTests
{
    [Fact]
    public void ShowsOwnLicenseAndThirdPartyNotices()
    {
        using LicensesForm form = new();
        string text = form.Controls.OfType<TextBox>().Single().Text;

        Assert.StartsWith("MIT License", text);
        Assert.Contains(".NET Runtime - THIRD-PARTY-NOTICES", text);
    }
}
