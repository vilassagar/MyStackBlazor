using AngleSharp.Dom;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using MyStackBlazor.Components.Layout;
using MyStackBlazor.Components.Navigation;
using MyStackBlazor.Components.Overlays;

namespace MyStackBlazor.UnitTests.Components;

// Toasts give people time to read (WCAG 2.2.1), the splitter resizes without a mouse (2.1.1),
// and the navigation menu follows the APG disclosure navigation pattern (2.1.1, 4.1.2).
public class ToastSplitterNavMenuA11yTests : TestContext
{
    public ToastSplitterNavMenuA11yTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    // ---------- Toasts ----------

    private (IRenderedComponent<StackToaster> Cut, ToastService Svc) RenderToaster(bool pauseOnHover = true)
    {
        Services.AddSingleton<ToastService>();
        var svc = Services.GetRequiredService<ToastService>();
        var cut = RenderComponent<StackToaster>(p => p.Add(t => t.PauseOnHover, pauseOnHover));
        return (cut, svc);
    }

    [Fact]
    public void Expired_Toast_Leaves_The_Screen()
    {
        var (cut, svc) = RenderToaster();

        // Called off the renderer's thread on purpose: the timer fires there too.
        svc.Show("Saved", duration: 300);

        cut.WaitForAssertion(() => cut.FindAll("[data-msb-toast]").Should().HaveCount(1), TimeSpan.FromSeconds(2));
        cut.WaitForAssertion(() => cut.FindAll("[data-msb-toast]").Should().BeEmpty(), TimeSpan.FromSeconds(3));
    }

    [Fact]
    public async Task Hovering_A_Toast_Pauses_And_Leaving_Resumes()
    {
        var (cut, svc) = RenderToaster();
        await cut.InvokeAsync(() => svc.Show("Saved", duration: 0));

        await cut.Find("[data-msb-toast]").TriggerEventAsync("onmouseenter", new MouseEventArgs());
        svc.IsPaused.Should().BeTrue();

        await cut.Find("[data-msb-toast]").TriggerEventAsync("onmouseleave", new MouseEventArgs());
        svc.IsPaused.Should().BeFalse();
    }

    [Fact]
    public async Task Focus_Inside_The_Region_Pauses()
    {
        var (cut, svc) = RenderToaster();
        await cut.InvokeAsync(() => svc.Show("Saved", duration: 0));

        await cut.Find("section").TriggerEventAsync("onfocusin", new FocusEventArgs());
        svc.IsPaused.Should().BeTrue();

        await cut.Find("section").TriggerEventAsync("onfocusout", new FocusEventArgs());
        svc.IsPaused.Should().BeFalse();
    }

    [Fact]
    public async Task PauseOnHover_False_Keeps_Timers_Running()
    {
        var (cut, svc) = RenderToaster(pauseOnHover: false);
        await cut.InvokeAsync(() => svc.Show("Saved", duration: 0));

        await cut.Find("[data-msb-toast]").TriggerEventAsync("onmouseenter", new MouseEventArgs());

        svc.IsPaused.Should().BeFalse();
    }

    [Fact]
    public async Task Paused_Toast_Outlives_Its_Duration_Then_Expires_After_Resume()
    {
        var svc = new ToastService();
        svc.Show("Saved", duration: 200);
        svc.Pause();

        await Task.Delay(600);
        svc.Toasts.Should().HaveCount(1, "a paused toast keeps the time it had left");

        svc.Resume();
        await WaitUntil(() => svc.Toasts.Count == 0);
        svc.Toasts.Should().BeEmpty();
    }

    [Fact]
    public async Task Toast_Shown_While_Paused_Waits_For_Resume()
    {
        var svc = new ToastService();
        svc.Pause();
        svc.Show("Saved", duration: 100);

        await Task.Delay(400);
        svc.Toasts.Should().HaveCount(1);

        svc.Resume();
        await WaitUntil(() => svc.Toasts.Count == 0);
        svc.Toasts.Should().BeEmpty();
    }

    private static async Task WaitUntil(Func<bool> done)
    {
        for (var i = 0; i < 60 && !done(); i++) await Task.Delay(50);
    }

    // ---------- Splitter ----------

    private IRenderedComponent<StackSplitter> RenderSplitter(bool horizontal = true) =>
        RenderComponent<StackSplitter>(p => p
            .Add(s => s.Horizontal, horizontal)
            .AddChildContent(b =>
            {
                b.OpenComponent<StackSplitterPane>(0);
                b.AddAttribute(1, "Size", "30%");
                b.AddAttribute(2, "ChildContent", (RenderFragment)(c => c.AddContent(0, "Files")));
                b.CloseComponent();
                b.OpenComponent<StackSplitterPane>(3);
                b.AddAttribute(4, "IsLast", true);
                b.AddAttribute(5, "ChildContent", (RenderFragment)(c => c.AddContent(0, "Editor")));
                b.CloseComponent();
            }));

    [Fact]
    public void Splitter_Divider_Is_A_Focusable_Separator_For_Its_Pane()
    {
        var cut = RenderSplitter();

        var divider = cut.Find("[role=separator]");
        cut.FindAll("[role=separator]").Should().HaveCount(1, "the last pane has no divider");
        divider.GetAttribute("tabindex").Should().Be("0");
        divider.GetAttribute("aria-label").Should().Be("Resize panes");
        divider.GetAttribute("aria-orientation").Should().Be("vertical");

        var paneId = divider.GetAttribute("aria-controls");
        paneId.Should().NotBeNullOrEmpty();
        cut.Find($"#{paneId}").TextContent.Should().Contain("Files");

        var init = JSInterop.VerifyInvoke("MyStackBlazor.splitterInit");
        init.Arguments[1].Should().Be(true);
        init.Arguments[2].Should().Be(5.0);
    }

    [Fact]
    public void Stacked_Splitter_Has_A_Horizontal_Divider()
    {
        var cut = RenderSplitter(horizontal: false);

        cut.Find("[role=separator]").GetAttribute("aria-orientation").Should().Be("horizontal");
        JSInterop.VerifyInvoke("MyStackBlazor.splitterInit").Arguments[1].Should().Be(false);
    }

    // ---------- Navigation menu ----------

    private static void AddLink(RenderTreeBuilder b, int seq, string text)
    {
        b.OpenComponent<StackNavigationMenuLink>(seq);
        b.AddAttribute(seq + 1, "Href", "/" + text.ToLowerInvariant());
        b.AddAttribute(seq + 2, "ChildContent", (RenderFragment)(t => t.AddContent(0, text)));
        b.CloseComponent();
    }

    private static RenderFragment DropdownItem(string trigger, string link) => b =>
    {
        b.OpenComponent<StackNavigationMenuItem>(0);
        b.AddAttribute(1, "ChildContent", (RenderFragment)(ib =>
        {
            ib.OpenComponent<StackNavigationMenuTrigger>(0);
            ib.AddAttribute(1, "ChildContent", (RenderFragment)(t => t.AddContent(0, trigger)));
            ib.CloseComponent();
            ib.OpenComponent<StackNavigationMenuContent>(2);
            ib.AddAttribute(3, "ChildContent", (RenderFragment)(c => AddLink(c, 0, link)));
            ib.CloseComponent();
        }));
        b.CloseComponent();
    };

    private static RenderFragment LinkItem(string link) => b =>
    {
        b.OpenComponent<StackNavigationMenuItem>(0);
        b.AddAttribute(1, "ChildContent", (RenderFragment)(ib => AddLink(ib, 0, link)));
        b.CloseComponent();
    };

    private IRenderedComponent<StackNavigationMenu> RenderNav() =>
        RenderComponent<StackNavigationMenu>(p => p
            .Add(m => m.AriaLabel, "Main")
            .AddChildContent<StackNavigationMenuList>(l => l.AddChildContent(b =>
            {
                b.AddContent(0, DropdownItem("Products", "Laptops"));
                b.AddContent(1, DropdownItem("Support", "Contact"));
                b.AddContent(2, LinkItem("Pricing"));
            })));

    private static IElement Trigger(IRenderedFragment cut, string text) =>
        cut.FindAll("button").Single(b => b.TextContent.Contains(text));

    [Fact]
    public void Nav_Is_Labelled_And_Wires_Arrow_Keys()
    {
        var cut = RenderNav();

        cut.Find("nav").GetAttribute("aria-label").Should().Be("Main");
        JSInterop.VerifyInvoke("MyStackBlazor.navMenuKeys");
    }

    [Fact]
    public void Trigger_Points_At_Its_Panel_Only_While_Open()
    {
        var cut = RenderNav();
        Trigger(cut, "Products").HasAttribute("aria-controls").Should().BeFalse("the panel is not in the page yet");

        Trigger(cut, "Products").Click();

        var trigger = Trigger(cut, "Products");
        var panel = cut.Find("[data-msb-nav-panel]");
        trigger.GetAttribute("aria-expanded").Should().Be("true");
        trigger.GetAttribute("aria-controls").Should().Be(panel.Id);
        trigger.HasAttribute("data-msb-nav-top").Should().BeTrue();
        panel.QuerySelector("a")!.HasAttribute("data-msb-nav-top").Should().BeFalse("panel links use Up and Down");
        cut.FindAll("a").Single(a => a.TextContent.Contains("Pricing"))
            .HasAttribute("data-msb-nav-top").Should().BeTrue("top-level links use Left and Right");
    }

    [Fact]
    public void Opening_One_Panel_Closes_The_Other()
    {
        var cut = RenderNav();

        Trigger(cut, "Products").Click();
        Trigger(cut, "Support").Click();

        cut.FindAll("[data-msb-nav-panel]").Should().HaveCount(1);
        cut.Find("[data-msb-nav-panel]").TextContent.Should().Contain("Contact");
        Trigger(cut, "Products").GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public async Task Escape_Closes_The_Panel_And_Returns_Focus_To_Its_Trigger()
    {
        var cut = RenderNav();
        Trigger(cut, "Products").Click();

        await cut.Find("[data-msb-nav-panel] a").TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "Escape" });

        cut.FindAll("[data-msb-nav-panel]").Should().BeEmpty();
        JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact]
    public async Task ArrowDown_On_A_Closed_Trigger_Opens_And_Focuses_The_First_Link()
    {
        var cut = RenderNav();

        await Trigger(cut, "Products").TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowDown" });

        var panel = cut.Find("[data-msb-nav-panel]");
        JSInterop.VerifyInvoke("MyStackBlazor.navMenuFocusFirst").Arguments[0].Should().Be(panel.Id);
    }

    [Fact]
    public void Focus_Leaving_The_Item_Closes_Its_Panel()
    {
        var cut = RenderNav();
        Trigger(cut, "Products").Click();

        _ = cut.Find("li").TriggerEventAsync("onfocusout", new FocusEventArgs());

        cut.WaitForAssertion(() => cut.FindAll("[data-msb-nav-panel]").Should().BeEmpty(), TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task Focus_Moving_Inside_The_Item_Keeps_Its_Panel_Open()
    {
        var cut = RenderNav();
        Trigger(cut, "Products").Click();

        var pending = cut.Find("li").TriggerEventAsync("onfocusout", new FocusEventArgs());
        await cut.Find("li").TriggerEventAsync("onfocusin", new FocusEventArgs());
        await pending;
        await Task.Delay(300);

        cut.FindAll("[data-msb-nav-panel]").Should().HaveCount(1);
    }
}
