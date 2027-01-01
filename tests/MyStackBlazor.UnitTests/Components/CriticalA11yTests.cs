using MyStackBlazor.Components.Blocks.Listing;
using MyStackBlazor.Components.Common;
using MyStackBlazor.Components.Form;
using MyStackBlazor.Components.Navigation;
using MyStackBlazor.Components.Overlays;
using MyStackBlazor.DataGrid;

namespace MyStackBlazor.UnitTests.Components;

/// <summary>Structure and names that axe rates critical when they are missing.</summary>
public class CriticalA11yTests : TestContext
{
    public CriticalA11yTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    [Theory]
    [InlineData(null)]
    [InlineData("mine")]
    public void Toggle_Labels_Point_At_Their_Button_And_Leave_The_Click_To_The_Browser(string? id)
    {
        var cuts = new IRenderedFragment[]
        {
            RenderComponent<StackSwitch>(p => p.Add(c => c.Id, id).Add(c => c.Label, "L")),
            RenderComponent<StackCheckbox>(p => p.Add(c => c.Id, id).Add(c => c.Label, "L")),
            RenderComponent<StackRadioGroupItem>(p => p.Add(c => c.Id, id).Add(c => c.Label, "L")),
        };
        foreach (var cut in cuts)
        {
            var label = cut.Find("label");
            label.GetAttribute("for").Should().NotBeNullOrEmpty().And.Be(cut.Find("button").Id);
            if (id is not null) label.GetAttribute("for").Should().Be(id);
            // A second handler here would toggle twice, because the browser also clicks the button.
            label.Invoking(l => l.Click()).Should().Throw<MissingEventHandlerException>();
        }
    }

    [Fact]
    public void Color_Palette_Groups_Tiles_Into_Rows()
    {
        var cut = RenderComponent<StackColorPalette>(p => p
            .Add(c => c.Colors, ["#111111", "#222222", "#333333", "#444444", "#555555"]).Add(c => c.Columns, 2));
        cut.FindAll("[role=grid] > [role=row]").Select(r => r.QuerySelectorAll("[role=gridcell]").Length)
            .Should().Equal(2, 2, 1);
    }

    [Fact]
    public void Command_Options_Live_In_A_Named_Listbox()
    {
        var cut = RenderComponent<StackCommandList>(p => p.AddChildContent<StackCommandGroup>(g => g
            .Add(c => c.Heading, "Files")
            .AddChildContent<StackCommandItem>(i => i.Add(c => c.Disabled, true).AddChildContent("a.txt"))));
        cut.Find("[role=listbox]").GetAttribute("aria-label").Should().Be("Results");
        var group = cut.Find("[role=listbox] > [role=group]");
        cut.Find("#" + group.GetAttribute("aria-labelledby")).TextContent.Should().Be("Files");
        group.QuerySelector("[role=option]")!.GetAttribute("aria-disabled").Should().Be("true");
    }

    [Fact]
    public void Delete_Closes_The_Active_Closeable_Tab_Only()
    {
        var closed = new List<string?>();
        var cut = RenderComponent<StackTabStrip>(p => p
            .Add(c => c.OnTabClose, (TabStripTabCloseEventArgs a) => closed.Add(a.TabId))
            .AddChildContent<StackTabStripTab>(t => t.Add(c => c.Id, "a").Add(c => c.Title, "A").Add(c => c.Closeable, true))
            .AddChildContent<StackTabStripTab>(t => t.Add(c => c.Id, "b").Add(c => c.Title, "B")));
        cut.Find("[role=tablist]").KeyDown("Delete");
        cut.Find("[role=tablist]").KeyDown("Delete");
        closed.Should().Equal("a");
    }

    [Fact]
    public void Separator_Has_Orientation_Only_When_It_Is_Semantic()
    {
        RenderComponent<StackSeparator>(p => p.Add(c => c.Orientation, "vertical"))
            .Find("[role=none]").HasAttribute("aria-orientation").Should().BeFalse();
        RenderComponent<StackSeparator>(p => p.Add(c => c.Orientation, "vertical").Add(c => c.Decorative, false))
            .Find("[role=separator]").GetAttribute("aria-orientation").Should().Be("vertical");
    }

    [Fact]
    public void Form_Block_Labels_Point_At_Their_Inputs()
    {
        var cut = RenderComponent<StackSignUpForm>();
        var targets = cut.FindAll("label").Select(l => l.GetAttribute("for")).ToList();
        targets.Should().HaveCount(5).And.OnlyHaveUniqueItems();
        targets.Should().Equal(cut.FindAll("input").Select(i => i.Id));
    }

    [Fact]
    public void Data_Grid_Role_Holds_Rows_But_Not_Toolbar_Or_Pager()
    {
        var cut = RenderComponent<MsDataGrid<string>>(p => p
            .Add(c => c.Items, ["x", "y"]).Add(c => c.Pageable, true)
            .Add(c => c.SelectionMode, MyStackBlazor.DataGrid.Models.SelectionMode.Multiple)
            .AddChildContent<MsDataGridColumn<string>>(col => col
                .Add(c => c.Field, "Length").Add(c => c.Title, "Length").Add(c => c.SummaryFunc, _ => "sum")));
        cut.WaitForAssertion(() => cut.FindAll("[role=grid] input[aria-label='Select row']").Should().HaveCount(2));
        cut.FindAll("[role=grid] .ms-datagrid__toolbar, [role=grid] .ms-datagrid__footer").Should().BeEmpty();
        cut.Find("#" + cut.Find("[role=grid]").GetAttribute("aria-owns")).GetAttribute("role").Should().Be("row");
    }
}
