using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace MyStackBlazor.E2ETests;

public class ToggleLabelTests : PageTest
{
    /// <summary>Only a real browser forwards a label click to its button, so bUnit cannot catch a double toggle.</summary>
    [Test]
    public async Task Clicking_A_Switch_Label_Toggles_It_Once()
    {
        var baseUrl = new Uri(Environment.GetEnvironmentVariable("DEMO_BASE_URL") ?? "http://127.0.0.1:5080/");
        await Page.GotoAsync(new Uri(baseUrl, "/forms").AbsoluteUri);
        var toggle = Page.Locator("#sw-dark");
        await Expect(toggle).ToHaveAttributeAsync("aria-checked", "false");
        await Page.Locator("label[for=sw-dark]").ClickAsync();
        await Expect(toggle).ToHaveAttributeAsync("aria-checked", "true");
    }
}
