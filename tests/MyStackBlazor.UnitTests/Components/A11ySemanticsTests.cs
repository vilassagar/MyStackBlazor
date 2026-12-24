using MyStackBlazor.Components.Layout;
using Microsoft.Extensions.DependencyInjection;
using MyStackBlazor.Components.Overlays;

namespace MyStackBlazor.UnitTests.Components;

// Collapsed content leaves the tab order, the slider thumb shows keyboard focus,
// and only error toasts interrupt screen readers (WCAG 2.4.3, 2.4.7, 4.1.3).
public class A11ySemanticsTests : TestContext
{
    [Fact]
    public void Collapsed_AccordionItem_Panel_Is_Inert_And_Linked()
    {
        var cut = RenderComponent<Accordion>(p => p
            .AddChildContent<AccordionItem>(i => i
                .Add(ai => ai.Title, "Section")
                .Add(ai => ai.Value, "s1")
                .AddChildContent("<a href=\"#x\">Hidden link</a>")));

        var button = cut.Find("button");
        var panel = cut.Find("[role=region]");

        panel.HasAttribute("inert").Should().BeTrue();
        button.GetAttribute("aria-controls").Should().Be(panel.Id);
        panel.GetAttribute("aria-labelledby").Should().Be(button.Id);
    }

    [Fact]
    public async Task Expanded_AccordionItem_Panel_Is_Not_Inert()
    {
        var cut = RenderComponent<Accordion>(p => p
            .AddChildContent<AccordionItem>(i => i
                .Add(ai => ai.Title, "Section")
                .Add(ai => ai.Value, "s1")
                .AddChildContent("Content")));

        await cut.Find("button").ClickAsync(new MouseEventArgs());

        cut.Find("[role=region]").HasAttribute("inert").Should().BeFalse();
    }

    [Fact]
    public void Slider_Thumb_Shows_Focus_Of_The_Range_Input()
    {
        var cut = RenderComponent<Slider>();

        cut.Find("input[type=range]").ClassList.Should().Contain("peer");
        var thumb = cut.Find("div[aria-hidden=true].rounded-full.border-primary");
        thumb.ClassList.Should().Contain("peer-focus-visible:ring-2");
    }

    [Fact]
    public async Task Toaster_Announces_Errors_As_Alerts_And_Others_Politely()
    {
        Services.AddSingleton<ToastService>();
        var svc = Services.GetRequiredService<ToastService>();
        var cut = RenderComponent<StackToaster>();

        cut.Find("[role=status]").GetAttribute("aria-live").Should().Be("polite");
        cut.FindAll("[role=alert]").Should().ContainSingle("the alert region exists before any toast");

        await cut.InvokeAsync(() => svc.Show("Saved", variant: "success", duration: 0));
        await cut.InvokeAsync(() => svc.Show("Upload failed", variant: "destructive", duration: 0));

        cut.Find("[role=status]").TextContent.Should().Contain("Saved").And.NotContain("Upload failed");
        cut.Find("[role=alert]").TextContent.Should().Contain("Upload failed").And.NotContain("Saved");
    }
}
