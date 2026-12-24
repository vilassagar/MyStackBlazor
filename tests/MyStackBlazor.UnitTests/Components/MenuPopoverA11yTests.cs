using MyStackBlazor.Components.Navigation;
using MyStackBlazor.Components.Overlays;

namespace MyStackBlazor.UnitTests.Components;

// WAI-ARIA menu button and non-modal popover contracts (WCAG 2.1.1, 4.1.2).
public class MenuPopoverA11yTests : TestContext
{
    public MenuPopoverA11yTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private IRenderedComponent<StackDropdownMenu> RenderMenu(Action? onEdit = null) =>
        RenderComponent<StackDropdownMenu>(p => p
            .Add(m => m.Trigger, "<button>Actions</button>")
            .Add(m => m.Content, b =>
            {
                b.OpenComponent<StackDropdownMenuItem>(0);
                b.AddAttribute(1, "OnClick", EventCallback.Factory.Create(this, () => onEdit?.Invoke()));
                b.AddAttribute(2, "ChildContent", (RenderFragment)(x => x.AddContent(0, "Edit")));
                b.CloseComponent();
                b.OpenComponent<StackDropdownMenuItem>(3);
                b.AddAttribute(4, "Disabled", true);
                b.AddAttribute(5, "ChildContent", (RenderFragment)(x => x.AddContent(0, "Archive")));
                b.CloseComponent();
            }));

    private bool TriggerReported(bool expanded, bool? focus = null) =>
        JSInterop.Invocations.Any(i =>
            i.Identifier == "MyStackBlazor.popupTrigger"
            && Equals(i.Arguments[3], expanded)
            && (focus is null || Equals(i.Arguments[4], focus)));

    [Fact]
    public void Menu_Opens_From_ArrowDown_With_Focusable_Items()
    {
        var cut = RenderMenu();

        cut.Find("div").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        var menu = cut.Find("[role=menu]");
        menu.GetAttribute("aria-orientation").Should().Be("vertical");
        var items = cut.FindAll("[role=menuitem]");
        items.Should().HaveCount(2);
        items.Should().OnlyContain(i => i.GetAttribute("tabindex") == "-1");
        items[1].GetAttribute("aria-disabled").Should().Be("true");
        TriggerReported(expanded: true).Should().BeTrue();
    }

    [Fact]
    public void Menu_Escape_Closes_And_Returns_Focus_To_Trigger()
    {
        var cut = RenderMenu();
        cut.Find("div").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        cut.Find("div").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.FindAll("[role=menu]").Should().BeEmpty();
        TriggerReported(expanded: false, focus: true).Should().BeTrue();
    }

    [Fact]
    public void Menu_Item_Activates_With_Enter_And_Closes()
    {
        var edited = false;
        var cut = RenderMenu(() => edited = true);
        cut.Find("div").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        cut.FindAll("[role=menuitem]")[0].KeyDown(new KeyboardEventArgs { Key = "Enter" });

        edited.Should().BeTrue();
        cut.FindAll("[role=menu]").Should().BeEmpty();
    }

    [Fact]
    public void Popover_Opens_As_Labelled_Dialog_And_Escape_Closes()
    {
        var cut = RenderComponent<StackPopover>(p => p
            .Add(o => o.AriaLabel, "Filters")
            .Add(o => o.Trigger, "<button>Filters</button>")
            .Add(o => o.Content, "<label>Status <input /></label>"));

        cut.FindAll("div")[1].Click();
        var panel = cut.Find("[role=dialog]");
        panel.GetAttribute("aria-label").Should().Be("Filters");
        TriggerReported(expanded: true).Should().BeTrue();

        cut.Find("div").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.FindAll("[role=dialog]").Should().BeEmpty();
        TriggerReported(expanded: false, focus: true).Should().BeTrue();
    }
}
