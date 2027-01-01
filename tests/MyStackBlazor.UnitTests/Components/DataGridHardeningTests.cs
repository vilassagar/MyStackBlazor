using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MyStackBlazor.DataGrid;
using MyStackBlazor.DataGrid.Models;
using MyStackBlazor.DataGrid.Services;
using Xunit;

namespace MyStackBlazor.UnitTests.Components;

/// <summary>Overlapping requests, large data sets, keyboard use and nested values in MsDataGrid.</summary>
public class DataGridHardeningTests : TestContext
{
    public sealed record Owner(string? Name);
    public sealed class Item
    {
        public string Name { get; set; } = "";
        public string? Team { get; set; }
        public Owner? Owner { get; set; }
    }

    /// <summary>Answers only when told to, and ignores cancellation like a careless provider would.</summary>
    private sealed class ManualProvider : IGridDataProvider<Item>
    {
        public List<(GridRequest Request, CancellationToken Token, TaskCompletionSource<GridDataResult<Item>> Answer)> Calls { get; } = [];

        public ValueTask<GridDataResult<Item>> GetDataAsync(GridRequest request, CancellationToken ct = default)
        {
            var answer = new TaskCompletionSource<GridDataResult<Item>>();
            Calls.Add((request, ct, answer));
            return new(answer.Task);
        }
    }

    public DataGridHardeningTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private static List<Item> Make(int count) => Enumerable.Range(1, count)
        .Select(i => new Item { Name = $"Item {i:0000}", Team = i % 2 == 0 ? "Even" : "Odd" }).ToList();

    private static GridDataResult<Item> Result(string name, int total = 1) => new([new Item { Name = name }], total);

    private static RenderFragment Columns(bool editable = false, string second = "Team") => b =>
    {
        b.OpenComponent<MsDataGridColumn<Item>>(0);
        b.AddAttribute(1, "Field", "Name");
        b.AddAttribute(2, "Title", "Name");
        b.AddAttribute(3, "Filterable", true);
        b.AddAttribute(4, "Editable", editable);
        b.AddAttribute(5, "ValueSetter", (Action<Item, string>)((i, v) => i.Name = v));
        b.CloseComponent();
        b.OpenComponent<MsDataGridColumn<Item>>(6);
        b.AddAttribute(7, "Field", second);
        b.AddAttribute(8, "Title", "Team");
        b.AddAttribute(9, "Groupable", true);
        b.CloseComponent();
    };

    private IRenderedComponent<MsDataGrid<Item>> Grid(Action<ComponentParameterCollectionBuilder<MsDataGrid<Item>>> extra, bool editable = false, string second = "Team", bool pageable = true) =>
        RenderComponent<MsDataGrid<Item>>(p =>
        {
            p.Add(x => x.ChildContent, Columns(editable, second)).Add(x => x.Pageable, pageable).Add(x => x.PageSize, 10);
            extra(p);
        });

    private static IReadOnlyList<AngleSharp.Dom.IElement> Rows(IRenderedFragment cut) => cut.FindAll("[data-row]");

    // ── Overlapping requests ──────────────────────────────────────────────

    [Fact]
    public void A_Late_Answer_Does_Not_Replace_A_Newer_One()
    {
        var provider = new ManualProvider();
        var cut = Grid(p => p.Add(x => x.DataProvider, provider));
        cut.Find("input[aria-label='Search grid']").Input("new");
        provider.Calls.Should().HaveCount(2);
        provider.Calls[0].Token.IsCancellationRequested.Should().BeTrue();

        cut.InvokeAsync(() => provider.Calls[1].Answer.SetResult(Result("newer")));
        cut.WaitForAssertion(() => Rows(cut).Single().TextContent.Should().Contain("newer"));
        cut.InvokeAsync(() => provider.Calls[0].Answer.SetResult(Result("older")));
        cut.Render();
        Rows(cut).Single().TextContent.Should().Contain("newer");
    }

    [Fact]
    public void Loading_Indicator_Stays_Until_The_Newest_Request_Ends()
    {
        var provider = new ManualProvider();
        var cut = Grid(p => p.Add(x => x.DataProvider, provider));
        cut.Find("input[aria-label='Search grid']").Input("new");
        cut.InvokeAsync(() => provider.Calls[0].Answer.SetResult(Result("older")));
        cut.Render();
        cut.FindAll("[aria-label=Loading]").Should().HaveCount(1);

        cut.InvokeAsync(() => provider.Calls[1].Answer.SetResult(Result("newer")));
        cut.WaitForAssertion(() => cut.FindAll("[aria-label=Loading]").Should().BeEmpty());
    }

    [Fact]
    public void Removing_The_Grid_Cancels_Its_Request()
    {
        var provider = new ManualProvider();
        Grid(p => p.Add(x => x.DataProvider, provider));
        DisposeComponents();
        provider.Calls.Single().Token.IsCancellationRequested.Should().BeTrue();
    }

    [Fact]
    public void A_Failed_Request_Stops_The_Indicator_And_Reaches_The_Error_Boundary()
    {
        var provider = new ManualProvider();
        var cut = RenderComponent<ErrorBoundary>(p => p
            .Add(x => x.ErrorContent, ex => $"<p id='failed'>{ex.Message}</p>")
            .AddChildContent<MsDataGrid<Item>>(g => g
                .Add(x => x.ChildContent, Columns()).Add(x => x.Pageable, true).Add(x => x.DataProvider, provider)));
        cut.InvokeAsync(() => provider.Calls[0].Answer.SetResult(Result("first")));
        cut.Find("input[aria-label='Search grid']").Input("x");
        cut.InvokeAsync(() => provider.Calls[1].Answer.SetException(new InvalidOperationException("server down")));
        cut.WaitForAssertion(() => cut.Find("#failed").TextContent.Should().Be("server down"));
    }

    [Fact]
    public void A_Page_That_No_Longer_Exists_Falls_Back_To_The_Last_One()
    {
        var items = Make(25);
        var cut = Grid(p => p.Add(x => x.Items, items));
        items.RemoveRange(12, 13); // The grid still offers page 3.
        cut.Find("button[aria-label='Last page']").Click();
        Rows(cut).Should().HaveCount(2);
        cut.Markup.Should().Contain("Page 2 of 2");
    }

    [Fact]
    public void Items_That_Arrive_After_The_First_Render_Are_Shown()
    {
        var cut = Grid(_ => { });
        cut.SetParametersAndRender(p => p.Add(x => x.Items, Make(3)));
        cut.WaitForAssertion(() => Rows(cut).Should().HaveCount(3));
    }

    // ── Large data sets ───────────────────────────────────────────────────

    [Fact]
    public void All_Items_Are_Grouped_But_A_Provider_Is_Asked_For_A_Limited_Number()
    {
        var cut = Grid(p => p.Add(x => x.Items, Make(12_000)).Add(x => x.ShowGroupPanel, true));
        cut.Find("button[title='Group by Team']").Click();
        cut.Instance.Should().NotBeNull();
        cut.Find("[role=grid]").GetAttribute("data-rows").Should().Be("12002");
        cut.FindAll("[data-row]").Count.Should().BeLessThan(1000, "a large grouped list is virtualized");

        var provider = new ManualProvider();
        var remote = Grid(p => p.Add(x => x.DataProvider, provider).Add(x => x.ShowGroupPanel, true));
        remote.InvokeAsync(() => provider.Calls[0].Answer.SetResult(Result("a", 50_000)));
        remote.Find("button[title='Group by Team']").Click();
        provider.Calls[1].Request.Page.Count.Should().Be(10_000);
        remote.InvokeAsync(() => provider.Calls[1].Answer.SetResult(new(Make(100), 50_000)));
        remote.WaitForAssertion(() => remote.Markup.Should().Contain("groups use the first 100"));
    }

    [Fact]
    public async Task In_Memory_Rows_Are_Sorted_Once_While_Scrolling()
    {
        var reads = 0;
        var items = Make(1000);
        var provider = new InMemoryGridDataProvider<Item>(items, new Dictionary<string, Func<Item, object?>> { ["Name"] = i => { reads++; return i.Name; } }) { CacheView = true };
        IReadOnlyList<SortDescriptor> sort = [new("Name", SortDirection.Descending)];
        GridRequest Page(int start) => new(new PageDescriptor(start, 20), sort, [], null);

        (await provider.GetDataAsync(Page(0))).Items.First().Name.Should().Be("Item 1000");
        var first = reads;
        (await provider.GetDataAsync(Page(500))).Items.First().Name.Should().Be("Item 0500");
        reads.Should().Be(first);

        items.Add(new Item { Name = "Item 9999" });
        (await provider.GetDataAsync(Page(0))).Items.First().Name.Should().Be("Item 9999");
        items[0].Name = "Item 99999";
        provider.Invalidate();
        (await provider.GetDataAsync(Page(0))).Items.First().Name.Should().Be("Item 99999");
    }

    [Fact]
    public async Task In_Memory_Provider_Honours_Cancellation()
    {
        var provider = new InMemoryGridDataProvider<Item>(Make(1));
        var act = async () => await provider.GetDataAsync(new GridRequest(new PageDescriptor(0, 1), [], [], null), new CancellationToken(true));
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public void Select_All_Works_Without_Paging_And_Keeps_Other_Pages()
    {
        IReadOnlyList<Item> selected = [];
        var all = Grid(p => p.Add(x => x.Items, Make(300))
            .Add(x => x.SelectionMode, SelectionMode.Multiple).Add(x => x.SelectedItemsChanged, s => selected = s), pageable: false);
        all.Find("input[aria-label='Select all rows']").Change(true);
        selected.Should().HaveCount(300);
        all.Find("input[aria-label='Select all rows']").Change(false);
        selected.Should().BeEmpty();

        var paged = Grid(p => p.Add(x => x.Items, Make(30))
            .Add(x => x.SelectionMode, SelectionMode.Multiple).Add(x => x.SelectedItemsChanged, s => selected = s));
        paged.Find("input[aria-label='Select all rows']").Change(true);
        paged.Find("button[aria-label='Next page']").Click();
        paged.Find("input[aria-label='Select all rows']").HasAttribute("checked").Should().BeFalse();
        paged.Find("input[aria-label='Select all rows']").Change(true);
        selected.Should().HaveCount(20);
        paged.Find("input[aria-label='Select all rows']").Change(false);
        selected.Should().HaveCount(10);
    }

    // ── Values ────────────────────────────────────────────────────────────

    [Fact]
    public void Nested_Paths_Are_Shown_And_Nulls_Are_Blank()
    {
        List<Item> items = [new() { Name = "A", Owner = new("Sam") }, new() { Name = "B", Owner = new(null) }, new() { Name = "C" }];
        var cut = Grid(p => p.Add(x => x.Items, items), second: "Owner.Name");
        Rows(cut)[0].TextContent.Should().Contain("Sam");
        Rows(cut).Should().HaveCount(3);
    }

    [Fact]
    public async Task Does_Not_Contain_Excludes_Matches_And_Keeps_Blanks()
    {
        List<Item> items = [new() { Name = "A", Team = "Red team" }, new() { Name = "B", Team = "Blue" }, new() { Name = "C" }];
        var result = await new InMemoryGridDataProvider<Item>(items).GetDataAsync(new GridRequest(
            new PageDescriptor(0, 10), [], [new("Team", FilterOperator.NotContains, "red")], null));
        result.Items.Select(i => i.Name).Should().Equal("B", "C");
    }

    // ── Grouping ──────────────────────────────────────────────────────────

    [Fact]
    public void Groups_Collapse_And_Stay_Collapsed_After_A_Refresh()
    {
        var cut = Grid(p => p.Add(x => x.Items, Make(10)).Add(x => x.ShowGroupPanel, true));
        cut.Find("button[title='Group by Team']").Click();
        Rows(cut).Should().HaveCount(10);
        cut.Find("button[aria-expanded=true]:not([aria-haspopup])").Click();
        Rows(cut).Should().HaveCount(5);
        cut.Find("button[aria-expanded=false]:not([aria-haspopup]):not([aria-label])").TextContent.Should().Contain("Team");
        cut.SetParametersAndRender(p => p.Add(x => x.Items, Make(10)));
        Rows(cut).Should().HaveCount(5);
    }

    // ── Keyboard ──────────────────────────────────────────────────────────

    [Fact]
    public void Keys_From_A_Cell_Control_Do_Not_Activate_The_Row()
    {
        IReadOnlyList<Item> selected = [];
        var cut = Grid(p => p.Add(x => x.Items, Make(3)).Add(x => x.SelectionMode, SelectionMode.Multiple)
            .Add(x => x.SelectedItemsChanged, s => selected = s));
        cut.Find("[data-row] input[type=checkbox]").KeyDown(new KeyboardEventArgs { Key = " " });
        selected.Should().BeEmpty();
        cut.Find("[data-row]").KeyDown(new KeyboardEventArgs { Key = " " });
        selected.Should().HaveCount(1);
        cut.Find("[data-row]").KeyDown("Enter");
        selected.Should().BeEmpty();
    }

    [Fact]
    public void Cell_Edit_Opens_From_The_Keyboard_And_Saves_Once()
    {
        var saved = 0;
        var items = Make(2);
        var cut = Grid(p => p.Add(x => x.Items, items).Add(x => x.EditMode, EditMode.Cell).Add(x => x.OnRowSaved, (Item _) => saved++), editable: true);
        cut.Find("[data-row] [data-cell]").KeyDown("Enter");
        var input = cut.Find("[data-row] input[data-cell]");
        input.Input("Changed");
        input.KeyDown("Enter");
        items[0].Name.Should().Be("Changed");
        saved.Should().Be(1);
    }

    [Fact]
    public void Escape_Cancels_A_Cell_Edit()
    {
        var items = Make(2);
        var cut = Grid(p => p.Add(x => x.Items, items).Add(x => x.EditMode, EditMode.Cell), editable: true);
        cut.Find("[data-row] [data-cell]").Click();
        var input = cut.Find("[data-row] input[data-cell]");
        input.Input("Changed");
        input.KeyDown("Escape");
        items[0].Name.Should().Be("Item 0001");
    }

    [Fact]
    public void Batch_Mode_Shows_Inputs_And_Saves_Them_Together()
    {
        var items = Make(3);
        var cut = Grid(p => p.Add(x => x.Items, items).Add(x => x.EditMode, EditMode.Batch), editable: true);
        var inputs = cut.FindAll("[data-row] input");
        inputs.Should().HaveCount(3);
        inputs[0].Input("One");
        items[0].Name.Should().Be("Item 0001");
        cut.FindAll("button").Single(b => b.TextContent.Contains("Save All")).Click();
        items[0].Name.Should().Be("One");
    }

    [Fact]
    public void Escape_Closes_The_Grid_Menus()
    {
        var cut = Grid(p => p.Add(x => x.Items, Make(3)));
        cut.Find("button[aria-label='Filter Name']").Click();
        cut.Find("[role=dialog][aria-label='Filter Name']").KeyDown("Escape");
        cut.FindAll("[role=dialog]").Should().BeEmpty();
        cut.Find("button[aria-label='Export options']").Click();
        cut.FindAll("button").Should().Contain(b => b.TextContent.Contains("CSV"));
        cut.Find("button[aria-label='Export options']").KeyDown("Escape");
        cut.FindAll("button").Should().NotContain(b => b.TextContent.Contains("CSV"));
    }

    [Fact]
    public void Rows_Report_Their_Position_In_The_Whole_Data_Set()
    {
        var cut = Grid(p => p.Add(x => x.Items, Make(25)));
        cut.Find("button[aria-label='Next page']").Click();
        cut.Find("[role=grid]").GetAttribute("aria-rowcount").Should().Be("27"); // 25 and two header rows
        Rows(cut)[0].GetAttribute("aria-rowindex").Should().Be("13");
    }
}
