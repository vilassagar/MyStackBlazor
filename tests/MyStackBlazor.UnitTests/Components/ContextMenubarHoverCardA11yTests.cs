using MyStackBlazor.Components.Navigation;
using MyStackBlazor.Components.Overlays;

namespace MyStackBlazor.UnitTests.Components;

// Keyboard contracts for the context menu, menubar and hover card (WCAG 2.1.1, 1.4.13, 4.1.2).
public class ContextMenubarHoverCardA11yTests : TestContext
{
    public ContextMenubarHoverCardA11yTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private bool Called(string identifier, params object[] args) =>
        JSInterop.Invocations.Any(i => i.Identifier == identifier
            && args.Select((a, n) => Equals(i.Arguments.ElementAtOrDefault(n + 1), a)).All(x => x));

    private IRenderedComponent<StackContextMenu> RenderContextMenu(Action? onCopy = null) =>
        RenderComponent<StackContextMenu>(p => p
            .AddChildContent("<button>File</button>")
            .Add(m => m.MenuContent, b =>
            {
                b.OpenComponent<StackContextMenuItem>(0);
                b.AddAttribute(1, "OnClick", EventCallback.Factory.Create(this, () => onCopy?.Invoke()));
                b.AddAttribute(2, "ChildContent", (RenderFragment)(x => x.AddContent(0, "Copy")));
                b.CloseComponent();
            }));

    [Fact]
    public async Task ContextMenu_Opens_Saves_Focus_And_Moves_Into_The_Menu()
    {
        var cut = RenderContextMenu();

        await cut.Find("div").TriggerEventAsync("oncontextmenu", new MouseEventArgs { ClientX = 10, ClientY = 20 });

        cut.Find("[role=menu]").GetAttribute("aria-orientation").Should().Be("vertical");
        cut.Find("[role=menuitem]").GetAttribute("tabindex").Should().Be("-1");
        JSInterop.Invocations.Should().Contain(i => i.Identifier == "MyStackBlazor.focusSave");
        Called("MyStackBlazor.menuFocus", "first").Should().BeTrue();
    }

    [Fact]
    public async Task ContextMenu_Escape_Closes_And_Restores_Focus()
    {
        var cut = RenderContextMenu();
        await cut.Find("div").TriggerEventAsync("oncontextmenu", new MouseEventArgs());

        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.FindAll("[role=menu]").Should().BeEmpty();
        JSInterop.Invocations.Should().Contain(i => i.Identifier == "MyStackBlazor.focusRestore");
    }

    [Fact]
    public async Task ContextMenu_Item_Enter_Runs_Action_And_Closes()
    {
        var copied = false;
        var cut = RenderContextMenu(() => copied = true);
        await cut.Find("div").TriggerEventAsync("oncontextmenu", new MouseEventArgs());

        cut.Find("[role=menuitem]").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        copied.Should().BeTrue();
        cut.FindAll("[role=menu]").Should().BeEmpty();
    }

    private IRenderedComponent<StackMenubar> RenderMenubar() =>
        RenderComponent<StackMenubar>(p => p.AddChildContent(b =>
        {
            foreach (var (label, seq) in new[] { ("File", 0), ("Edit", 3) })
            {
                b.OpenComponent<StackMenubarMenu>(seq);
                b.AddAttribute(seq + 1, "Label", label);
                b.AddAttribute(seq + 2, "ChildContent", (RenderFragment)(x =>
                {
                    x.OpenComponent<StackDropdownMenuItem>(0);
                    x.AddAttribute(1, "ChildContent", (RenderFragment)(y => y.AddContent(0, $"{label} item")));
                    x.CloseComponent();
                }));
                b.CloseComponent();
            }
        }));

    [Fact]
    public void Menubar_Has_One_Tab_Stop_And_Arrows_Move_It()
    {
        var cut = RenderMenubar();
        var buttons = cut.FindAll("[role=menubar] button");
        buttons[0].GetAttribute("tabindex").Should().Be("0");
        buttons[1].GetAttribute("tabindex").Should().Be("-1");

        buttons[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        buttons = cut.FindAll("[role=menubar] button");
        buttons[0].GetAttribute("tabindex").Should().Be("-1");
        buttons[1].GetAttribute("tabindex").Should().Be("0");
    }

    [Fact]
    public void Menubar_ArrowDown_Opens_Labelled_Menu_And_Escape_Closes()
    {
        var cut = RenderMenubar();

        cut.FindAll("[role=menubar] button")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        var menu = cut.Find("[role=menu]");
        menu.GetAttribute("aria-label").Should().Be("File");
        cut.FindAll("[role=menubar] button")[0].GetAttribute("aria-expanded").Should().Be("true");
        Called("MyStackBlazor.menuFocus", "first").Should().BeTrue();

        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.FindAll("[role=menu]").Should().BeEmpty();
    }

    [Fact]
    public void HoverCard_Opens_On_Focus_And_Escape_Closes()
    {
        var cut = RenderComponent<StackHoverCard>(p => p
            .Add(h => h.Trigger, "<a href=\"#profile\">Profile</a>")
            .Add(h => h.Content, "<p>Profile card</p>"));

        cut.Find("div").FocusIn();
        cut.Markup.Should().Contain("Profile card");

        cut.Find("div").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        cut.Markup.Should().NotContain("Profile card");
    }
}
