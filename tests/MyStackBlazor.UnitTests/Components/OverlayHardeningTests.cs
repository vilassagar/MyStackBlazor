using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using MyStackBlazor.Components.Overlays;
using Xunit;

namespace MyStackBlazor.UnitTests.Components;

/// <summary>Names, Escape and focus in overlays, and DialogService requests that overlap or are cancelled.</summary>
public class OverlayHardeningTests : TestContext
{
    private readonly BunitJSModuleInterop _module;

    public OverlayHardeningTests()
    {
        Services.AddScoped<DialogService>();
        JSInterop.Mode = JSRuntimeMode.Loose;
        _module = JSInterop.SetupModule("./_content/MyStackBlazor/js/dialog.js");
        _module.Mode = JSRuntimeMode.Loose;
        _module.Setup<bool>("isTop", _ => true).SetResult(true);
    }

    [Fact]
    public void Window_Is_A_Named_Modal_That_Closes_On_Escape()
    {
        var open = true;
        var cut = RenderComponent<StackWindow>(p => p.Add(x => x.IsOpen, true).Add(x => x.Title, "Create project")
            .Add(x => x.IsOpenChanged, v => open = v));
        var dialog = cut.Find("[role=dialog]");
        dialog.GetAttribute("aria-modal").Should().Be("true");
        cut.Find("#" + dialog.GetAttribute("aria-labelledby")).TextContent.Should().Be("Create project");
        cut.Find("button").GetAttribute("aria-label").Should().Be("Close");
        _module.VerifyInvoke("activate");
        dialog.KeyDown("Escape");
        open.Should().BeFalse();
        _module.VerifyInvoke("deactivate");
    }

    [Fact]
    public void A_Window_That_Is_Not_Modal_Leaves_The_Focus_Alone()
    {
        var cut = RenderComponent<StackWindow>(p => p.Add(x => x.IsOpen, true).Add(x => x.Modal, false));
        cut.Find("[role=dialog]").HasAttribute("aria-modal").Should().BeFalse();
        cut.Find("[role=dialog]").GetAttribute("aria-label").Should().Be("Window");
        _module.Invocations["activate"].Should().BeEmpty();
    }

    [Fact]
    public void Viewers_Are_Named_Modals_That_Close_On_Escape()
    {
        var file = RenderComponent<StackFileViewer>(p => p.Add(x => x.IsOpen, true).Add(x => x.FileName, "a.zip"));
        file.Find("#" + file.Find("[role=dialog]").GetAttribute("aria-labelledby")).TextContent.Should().Be("a.zip");
        file.Find("[role=dialog]").KeyDown("Escape");
        file.FindAll("[role=dialog]").Should().BeEmpty();

        var image = RenderComponent<StackImageViewer>(p => p.Add(x => x.IsOpen, true)
            .Add(x => x.Images, [new() { Src = "a.png", Alt = "Lake" }, new() { Src = "b.png" }]));
        image.Find("[role=dialog]").GetAttribute("aria-label").Should().Be("Image viewer");
        image.Find("button[aria-current]").GetAttribute("aria-label").Should().Be("1 / 2 Lake");
        image.Find("[role=dialog]").KeyDown("Escape");
        image.FindAll("[role=dialog]").Should().BeEmpty();
    }

    [Fact]
    public void Popup_Is_Named_By_Its_Anchor_And_Closes_On_Escape()
    {
        var cut = RenderComponent<StackPopup>(p => p.Add(x => x.Anchor, "<button id=\"a\">Filters</button>").Add(x => x.Content, "<p>Body</p>"));
        cut.Find("#a").Click();
        var panel = cut.Find("[role=dialog]");
        cut.Find("#" + panel.GetAttribute("aria-labelledby")).TextContent.Should().Be("Filters");
        panel.KeyDown("Escape");
        cut.FindAll("[role=dialog]").Should().BeEmpty();
    }

    [Fact]
    public async Task The_Newest_Of_Two_Open_Requests_Is_On_Top()
    {
        var service = Services.GetRequiredService<DialogService>();
        var cut = RenderComponent<StackConfirmDialogHost>();
        Task<bool?> box = null!;
        Task<bool> confirm = null!;
        await cut.InvokeAsync(() => { box = service.ShowMessageBoxAsync("Box", "1"); });
        await cut.InvokeAsync(() => { confirm = service.ConfirmAsync("Confirm", "2"); });
        cut.FindAll("[role=alertdialog] h2").Select(h => h.TextContent).Should().Equal("Box", "Confirm");

        cut.FindAll("button").Single(b => b.TextContent.Trim() == "Continue").Click();
        (await confirm).Should().BeTrue();
        box.IsCompleted.Should().BeFalse();
        cut.FindAll("button").Single(b => b.TextContent == "OK").Click();
        (await box).Should().BeTrue();
    }

    [Fact]
    public async Task Cancelling_Closes_Only_The_Request_It_Belongs_To()
    {
        var service = Services.GetRequiredService<DialogService>();
        using var first = new CancellationTokenSource();
        using var second = new CancellationTokenSource();
        var replaced = service.ConfirmAsync("1", "", "Yes", "No", first.Token);
        var current = service.ConfirmAsync("2", "", "Yes", "No", second.Token);
        (await replaced).Should().BeFalse();
        first.Cancel();
        service.Current!.Title.Should().Be("2");
        second.Cancel();
        (await current).Should().BeFalse();
        service.Current.Should().BeNull();

        var box = service.ShowMessageBoxAsync(new MessageBoxOptions { Title = "3" }, new CancellationToken(true));
        (await box).Should().BeNull();
        service.CurrentMessageBox.Should().BeNull();
    }

    [Fact]
    public async Task Requests_From_Many_Threads_All_Complete()
    {
        var service = Services.GetRequiredService<DialogService>();
        var all = Enumerable.Range(0, 200).Select(i => Task.Run(() => service.ConfirmAsync($"{i}", ""))).ToArray();
        var last = Task.WhenAll(all);
        while (!last.IsCompleted)
        {
            if (service.Current is { } request) service.Resolve(request, true);
            await Task.Delay(1);
        }
        (await last).Should().Contain(true);
    }
}
