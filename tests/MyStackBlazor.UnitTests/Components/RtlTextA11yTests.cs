using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MyStackBlazor.Components.Navigation;
using MyStackBlazor.Components.Overlays;
using MyStackBlazor.Localization;

namespace MyStackBlazor.UnitTests.Components;

// Built-in words follow the page's language (WCAG 3.1.2) and layouts mirror in right-to-left pages.
public class RtlTextA11yTests : TestContext
{
    public RtlTextA11yTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private static readonly MsText German = new()
    {
        Pagination = "Seitennavigation",
        Notifications = "Benachrichtigungen",
        Dismiss = "Schließen",
        OpensInNewTab = "(öffnet in neuem Tab)",
    };

    private IRenderedComponent<TComponent> WithText<TComponent>(MsText text, Action<ComponentParameterCollectionBuilder<TComponent>> parameters)
        where TComponent : IComponent =>
        RenderComponent<TComponent>(p =>
        {
            p.AddCascadingValue(text);
            parameters(p);
        });

    [Fact]
    public void Components_Use_English_Without_MsText()
    {
        RenderComponent<Pagination>(p => p.Add(x => x.TotalPages, 3))
            .Find("nav").GetAttribute("aria-label").Should().Be("Pagination");
    }

    [Fact]
    public void Pagination_Reads_Its_Landmark_Name_From_MsText()
    {
        var cut = WithText<Pagination>(German, p => p.Add(x => x.TotalPages, 3));

        cut.Find("nav").GetAttribute("aria-label").Should().Be("Seitennavigation");
    }

    [Fact]
    public void External_Link_Announces_New_Tab_In_The_Page_Language()
    {
        var cut = WithText<StackLink>(German, p => p
            .Add(x => x.Href, "https://x.dev")
            .Add(x => x.External, true)
            .Add(x => x.ChildContent, (RenderFragment)(b => b.AddContent(0, "Docs"))));

        cut.Find("a").TextContent.Should().Contain("(öffnet in neuem Tab)");
    }

    [Fact]
    public async Task Toaster_Region_And_Dismiss_Button_Use_MsText_And_AriaLabel_Still_Wins()
    {
        Services.AddSingleton<ToastService>();
        var svc = Services.GetRequiredService<ToastService>();

        var translated = WithText<StackToaster>(German, _ => { });
        await translated.InvokeAsync(() => svc.Show("Gespeichert", duration: 0));
        translated.Find("section").GetAttribute("aria-label").Should().Be("Benachrichtigungen");
        translated.Find("[data-msb-toast] button").GetAttribute("aria-label").Should().Be("Schließen");

        var named = WithText<StackToaster>(German, p => p.Add(x => x.AriaLabel, "Alerts"));
        named.Find("section").GetAttribute("aria-label").Should().Be("Alerts");
    }

    [Fact]
    public void ToMsText_Reads_Keys_And_Keeps_English_For_Missing_Ones()
    {
        var localizer = new DictionaryLocalizer(new() { ["Close"] = "Fermer", ["NextMonth"] = "Mois suivant" });

        var text = localizer.ToMsText();

        text.Close.Should().Be("Fermer");
        text.NextMonth.Should().Be("Mois suivant");
        text.Previous.Should().Be("Previous");
        MsText.Default.Close.Should().Be("Close", "the shared default is never changed");
    }

    [Fact]
    public void Previous_And_Next_Arrows_Mirror_In_Right_To_Left_Pages()
    {
        var cut = RenderComponent<Pagination>(p => p.Add(x => x.TotalPages, 3));

        cut.FindAll("button svg").Should().NotBeEmpty()
            .And.OnlyContain(svg => svg.ClassList.Contains("rtl:-scale-x-100"));
    }

    [Fact]
    public void Close_Buttons_Sit_At_The_Inline_End()
    {
        JSInterop.SetupModule("./_content/MyStackBlazor/js/dialog.js");
        var cut = RenderComponent<StackDialog>(p => p.Add(x => x.IsOpen, true));

        var close = cut.Find("button[aria-label='Close']");
        close.ClassList.Should().Contain("end-3").And.NotContain("right-3");
    }

    private sealed class DictionaryLocalizer(Dictionary<string, string> values) : IStringLocalizer
    {
        public LocalizedString this[string name] =>
            values.TryGetValue(name, out var v) ? new(name, v) : new(name, name, resourceNotFound: true);

        public LocalizedString this[string name, params object[] arguments] => this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
            values.Select(kv => new LocalizedString(kv.Key, kv.Value));
    }
}
