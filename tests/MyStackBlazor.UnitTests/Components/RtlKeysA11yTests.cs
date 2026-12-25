using MyStackBlazor.Components.Layout;
using MyStackBlazor.Components.Navigation;

namespace MyStackBlazor.UnitTests.Components;

// In right-to-left pages Left and Right follow what the reader sees (WAI-ARIA APG, WCAG 2.1.1),
// and the rest of the built-in labels can be translated (WCAG 3.1.2).
public class RtlKeysA11yTests : TestContext
{
    public RtlKeysA11yTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private void PageIsRightToLeft() =>
        JSInterop.Setup<bool>("MyStackBlazor.isRtl", _ => true).SetResult(true);

    private IRenderedComponent<StackTabs> RenderTabs() =>
        RenderComponent<StackTabs>(p => p
            .Add(t => t.ActiveTab, "a")
            .AddChildContent(builder =>
            {
                builder.OpenComponent<StackTabsList>(0);
                builder.AddAttribute(1, "ChildContent", (RenderFragment)(b =>
                {
                    foreach (var (v, seq) in new[] { ("a", 0), ("b", 3), ("c", 6) })
                    {
                        b.OpenComponent<StackTabsTrigger>(seq);
                        b.AddAttribute(seq + 1, "Value", v);
                        b.AddAttribute(seq + 2, "ChildContent", (RenderFragment)(x => x.AddContent(0, v.ToUpper())));
                        b.CloseComponent();
                    }
                }));
                builder.CloseComponent();
            }));

    private static string Selected(IRenderedFragment cut) =>
        cut.FindAll("[role=tab]").Single(t => t.GetAttribute("aria-selected") == "true").TextContent.Trim();

    [Fact]
    public async Task Tabs_ArrowLeft_Moves_To_The_Next_Tab_In_Right_To_Left_Pages()
    {
        PageIsRightToLeft();
        var cut = RenderTabs();

        await cut.FindAll("[role=tab]")[0].TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowLeft" });

        Selected(cut).Should().Be("B");
    }

    [Fact]
    public async Task Tabs_ArrowLeft_Still_Moves_Back_In_Left_To_Right_Pages()
    {
        var cut = RenderTabs();

        await cut.FindAll("[role=tab]")[0].TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowLeft" });

        Selected(cut).Should().Be("C", "it wraps to the last tab");
    }

    [Fact]
    public async Task Direction_Is_Read_Once_Per_Tab()
    {
        PageIsRightToLeft();
        var cut = RenderTabs();

        await cut.FindAll("[role=tab]")[0].TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowLeft" });
        await cut.FindAll("[role=tab]")[1].TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "Home" });
        await cut.FindAll("[role=tab]")[0].TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowLeft" });

        JSInterop.Invocations.Count(i => i.Identifier == "MyStackBlazor.isRtl").Should().Be(1,
            "Home is not a Left or Right key, and the first tab cached its answer");
    }

    [Fact]
    public async Task Resize_Handle_ArrowLeft_Grows_The_First_Panel_In_Right_To_Left_Pages()
    {
        PageIsRightToLeft();
        var cut = RenderComponent<StackResizablePanelGroup>(p => p.AddChildContent(b =>
        {
            b.OpenComponent<StackResizablePanel>(0);
            b.AddAttribute(1, "DefaultSize", 50.0);
            b.CloseComponent();
            b.OpenComponent<StackResizableHandle>(2);
            b.CloseComponent();
            b.OpenComponent<StackResizablePanel>(3);
            b.AddAttribute(4, "DefaultSize", 50.0);
            b.CloseComponent();
        }));

        await cut.Find("[role=separator]").TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowLeft" });

        cut.Find("[role=separator]").GetAttribute("aria-valuenow").Should().Be("55");
    }

    [Fact]
    public void Pagination_Page_Buttons_Use_MsText()
    {
        var text = new MsText { GoToPreviousPage = "Vorherige Seite", GoToNextPage = "Nächste Seite" };
        var cut = RenderComponent<Pagination>(p => p
            .AddCascadingValue(text)
            .Add(x => x.TotalPages, 3)
            .Add(x => x.CurrentPage, 2));

        cut.FindAll("button[aria-label='Vorherige Seite']").Should().ContainSingle();
        cut.FindAll("button[aria-label='Nächste Seite']").Should().ContainSingle();
    }

    [Fact]
    public void Every_MsText_Default_Is_Filled_In()
    {
        var empty = typeof(MsText).GetProperties()
            .Where(p => p.PropertyType == typeof(string))
            .Where(p => string.IsNullOrWhiteSpace((string?)p.GetValue(MsText.Default)))
            .Select(p => p.Name);

        empty.Should().BeEmpty();
    }
}
