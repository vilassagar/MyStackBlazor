using MyStackBlazor.Components.Data;
using MyStackBlazor.Components.Layout;

namespace MyStackBlazor.UnitTests.Components;

// Every drag has a keyboard and single-pointer alternative (WCAG 2.5.7, 2.1.1, 4.1.3).
public class ResizeSortA11yTests : TestContext
{
    public ResizeSortA11yTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private IRenderedComponent<StackResizablePanelGroup> RenderGroup() =>
        RenderComponent<StackResizablePanelGroup>(p => p.AddChildContent(b =>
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

    [Fact]
    public void Resize_Handle_Is_A_Focusable_Separator_With_A_Value()
    {
        var cut = RenderGroup();

        var handle = cut.Find("[role=separator]");
        handle.GetAttribute("tabindex").Should().Be("0");
        handle.GetAttribute("aria-label").Should().Be("Resize panels");
        handle.GetAttribute("aria-valuenow").Should().Be("50");
        handle.GetAttribute("aria-valuemin").Should().Be("10");
        handle.GetAttribute("aria-valuemax").Should().Be("90");
        cut.Find($"#{handle.GetAttribute("aria-controls")}").Should().NotBeNull();
    }

    [Fact]
    public void Resize_Handle_Moves_With_Arrow_Keys_Home_And_End()
    {
        var cut = RenderGroup();

        cut.Find("[role=separator]").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        cut.Find("[role=separator]").GetAttribute("aria-valuenow").Should().Be("55");

        cut.Find("[role=separator]").KeyDown(new KeyboardEventArgs { Key = "End" });
        cut.Find("[role=separator]").GetAttribute("aria-valuenow").Should().Be("90");

        cut.Find("[role=separator]").KeyDown(new KeyboardEventArgs { Key = "Home" });
        cut.Find("[role=separator]").GetAttribute("aria-valuenow").Should().Be("10");
    }

    private IRenderedComponent<StackSortableList<string>> RenderList(List<string> items, Action<IList<string>> changed, bool buttons = false) =>
        RenderComponent<StackSortableList<string>>(p => p
            .Add(s => s.Items, items)
            .Add(s => s.ShowMoveButtons, buttons)
            .Add(s => s.ItemsChanged, v => changed(v))
            .Add(s => s.ItemTemplate, item => $"<span>{item}</span>"));

    [Fact]
    public void Sortable_Item_Moves_With_Alt_Arrow_And_Is_Announced()
    {
        IList<string>? result = null;
        var cut = RenderList(new List<string> { "A", "B", "C" }, v => result = v);

        var items = cut.FindAll("[role=listitem]");
        items.Should().OnlyContain(i => i.GetAttribute("tabindex") == "0");
        items[0].KeyDown(new KeyboardEventArgs { Key = "ArrowDown", AltKey = true });

        result.Should().Equal("B", "A", "C");
        cut.Find("[role=status]").TextContent.Should().Be("Moved A to position 2 of 3.");
    }

    [Fact]
    public void Sortable_Arrow_Without_Alt_Does_Not_Move()
    {
        IList<string>? result = null;
        var cut = RenderList(new List<string> { "A", "B" }, v => result = v);

        cut.FindAll("[role=listitem]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        result.Should().BeNull();
    }

    [Fact]
    public void Sortable_Move_Buttons_Reorder_With_A_Single_Tap()
    {
        IList<string>? result = null;
        var cut = RenderList(new List<string> { "A", "B", "C" }, v => result = v, buttons: true);

        cut.Find("button[aria-label='Move A up']").HasAttribute("disabled").Should().BeTrue();
        cut.Find("button[aria-label='Move C up']").Click();

        result.Should().Equal("A", "C", "B");
    }
}
