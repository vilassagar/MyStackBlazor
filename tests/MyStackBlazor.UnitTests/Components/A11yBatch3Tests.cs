using MyStackBlazor.Components.Form;
using MyStackBlazor.Components.Navigation;
using MyStackBlazor.Components.Overlays;

namespace MyStackBlazor.UnitTests.Components;

// Keyboard and screen reader contracts from the WAI-ARIA tabs, tooltip and alert dialog
// patterns, plus an OTP input that accepts autofill and paste (WCAG 2.1.1, 1.4.13, 3.3.8).
public class A11yBatch3Tests : TestContext
{
    public A11yBatch3Tests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var module = JSInterop.SetupModule("./_content/MyStackBlazor/js/dialog.js");
        module.Mode = JSRuntimeMode.Loose;
        module.Setup<bool>("isTop", _ => true).SetResult(true);
    }

    private IRenderedComponent<StackTabs> RenderTabs(string? active = "a") =>
        RenderComponent<StackTabs>(p => p
            .Add(t => t.ActiveTab, active)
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
                builder.OpenComponent<StackTabsContent>(2);
                builder.AddAttribute(3, "Value", "b");
                builder.AddAttribute(4, "ChildContent", (RenderFragment)(x => x.AddContent(0, "Panel B")));
                builder.CloseComponent();
            }));

    [Fact]
    public void Tabs_ArrowRight_Selects_Next_And_Keeps_One_Tab_Stop()
    {
        var cut = RenderTabs("a");

        cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        var tabs = cut.FindAll("[role=tab]");
        tabs[1].GetAttribute("aria-selected").Should().Be("true");
        tabs.Count(t => t.GetAttribute("tabindex") == "0").Should().Be(1);
        tabs[1].GetAttribute("tabindex").Should().Be("0");
    }

    [Fact]
    public void Tabs_ArrowLeft_Wraps_And_End_Goes_Last()
    {
        var cut = RenderTabs("a");

        cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
        cut.FindAll("[role=tab]")[2].GetAttribute("aria-selected").Should().Be("true");

        cut.FindAll("[role=tab]")[2].KeyDown(new KeyboardEventArgs { Key = "Home" });
        cut.FindAll("[role=tab]")[0].GetAttribute("aria-selected").Should().Be("true");
    }

    [Fact]
    public void Tabs_Tab_And_Panel_Are_Linked()
    {
        var cut = RenderTabs("b");

        var tab = cut.FindAll("[role=tab]")[1];
        var panel = cut.Find("[role=tabpanel]");
        tab.GetAttribute("aria-controls").Should().Be(panel.Id);
        panel.GetAttribute("aria-labelledby").Should().Be(tab.Id);
        panel.GetAttribute("tabindex").Should().Be("0");
    }

    [Fact]
    public void Tabs_Without_Active_Tab_Still_Have_One_Tab_Stop()
    {
        var cut = RenderTabs(null);

        var tabs = cut.FindAll("[role=tab]");
        tabs.Count(t => t.GetAttribute("tabindex") == "0").Should().Be(1);
        tabs[0].GetAttribute("tabindex").Should().Be("0");
    }

    [Fact]
    public void Tooltip_Opens_On_Focus_Closes_On_Escape_And_Describes_Trigger()
    {
        var cut = RenderComponent<StackTooltip>(p => p
            .Add(t => t.Text, "Delete row")
            .AddChildContent("<button>Delete</button>"));

        var wrapper = cut.Find("div");
        wrapper.FocusIn();

        var tip = cut.Find("[role=tooltip]");
        tip.TextContent.Should().Be("Delete row");
        JSInterop.Invocations.Should().Contain(i =>
            i.Identifier == "MyStackBlazor.tooltipDescribe" && Equals(i.Arguments[1], tip.Id) && Equals(i.Arguments[2], true));

        cut.Find("div").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        cut.FindAll("[role=tooltip]").Should().BeEmpty();
    }

    [Fact]
    public void AlertDialog_Is_Named_And_Described_By_Its_Text()
    {
        var cut = RenderComponent<StackAlertDialog>(p => p
            .Add(a => a.IsOpen, true)
            .Add(a => a.Title, "Delete file?")
            .Add(a => a.Description, "This cannot be undone."));

        var dlg = cut.Find("[role=alertdialog]");
        dlg.GetAttribute("aria-labelledby").Should().Be(cut.Find("h2").Id);
        dlg.GetAttribute("aria-describedby").Should().Be(cut.Find("p").Id);
        dlg.GetAttribute("tabindex").Should().Be("-1");
    }

    [Fact]
    public void AlertDialog_Escape_Cancels()
    {
        var cancelled = false;
        bool? open = null;
        var cut = RenderComponent<StackAlertDialog>(p => p
            .Add(a => a.IsOpen, true)
            .Add(a => a.Title, "Delete file?")
            .Add(a => a.IsOpenChanged, v => open = v)
            .Add(a => a.OnCancel, () => cancelled = true));

        cut.Find("[role=alertdialog]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cancelled.Should().BeTrue();
        open.Should().BeFalse();
    }

    [Fact]
    public void InputOtp_Is_A_Labelled_Group_With_Autofill_On_First_Box()
    {
        var cut = RenderComponent<StackInputOtp>(p => p.Add(o => o.Length, 4));

        cut.Find("[role=group]").GetAttribute("aria-label").Should().Be("One-time code");
        var boxes = cut.FindAll("input");
        boxes.Should().HaveCount(4);
        boxes[0].GetAttribute("autocomplete").Should().Be("one-time-code");
        boxes[1].GetAttribute("autocomplete").Should().Be("off");
        boxes[2].GetAttribute("aria-label").Should().Be("Digit 3 of 4");
    }

    [Fact]
    public void InputOtp_Pasted_Code_Fills_All_Boxes()
    {
        string? value = null;
        var cut = RenderComponent<StackInputOtp>(p => p
            .Add(o => o.Length, 6)
            .Add(o => o.ValueChanged, v => value = v));

        cut.FindAll("input")[0].Input("123 456");

        value.Should().Be("123456");
    }
}
