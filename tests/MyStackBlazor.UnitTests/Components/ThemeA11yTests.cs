using MyStackBlazor.Components.Layout;
using MyStackBlazor.Components.Navigation;
using MyStackBlazor.Components.Overlays;

namespace MyStackBlazor.UnitTests.Components;

// Contrast, motion, forced colors, focus not obscured and target size (WCAG 1.4.3, 1.4.11,
// 2.3.3, 2.4.11, 2.5.8). CSS rules are checked in the Tailwind source the package is built from.
public class ThemeA11yTests : TestContext
{
    public ThemeA11yTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var module = JSInterop.SetupModule("./_content/MyStackBlazor/js/dialog.js");
        module.Mode = JSRuntimeMode.Loose;
    }

    private static string InputCss() =>
        File.ReadAllText(Path.Combine(FindRepoRoot(), "src", "MyStackBlazor", "tailwind", "input.css"));

    [Fact]
    public void Css_Removes_Motion_For_Reduced_Motion_Users()
    {
        var css = InputCss();
        css.Should().Contain("@media (prefers-reduced-motion: reduce)");
        css.Should().Contain("transition-duration: 0.01ms !important");
        css.Should().Contain("animation-duration: 0.01ms !important");
    }

    [Fact]
    public void Css_Maps_Checked_States_To_System_Colors_In_Forced_Colors()
    {
        var css = InputCss();
        css.Should().Contain("@media (forced-colors: active)");
        css.Should().Contain("[role=\"switch\"][aria-checked=\"true\"]");
        css.Should().Contain("Highlight");
    }

    [Fact]
    public void Css_Sets_Color_Scheme_Target_Size_And_Sticky_Offset()
    {
        var css = InputCss();
        css.Should().Contain(":root { color-scheme: light; }");
        css.Should().Contain("--msb-target: 24px");
        css.Should().Contain("--msb-target: 44px");
        css.Should().Contain("html:has([data-msb-sticky])");
    }

    [Fact]
    public void Carousel_Dots_Have_Full_Size_Targets_And_Mark_The_Current_Slide()
    {
        var cut = RenderComponent<StackCarousel>(p => p.AddChildContent(b =>
        {
            b.OpenComponent<StackCarouselSlide>(0);
            b.CloseComponent();
            b.OpenComponent<StackCarouselSlide>(1);
            b.CloseComponent();
        }));

        var dots = cut.FindAll("button[aria-label^='Go to slide']");
        dots.Should().HaveCount(2);
        dots.Should().OnlyContain(d => d.ClassList.Contains("msb-target"));
        dots[0].GetAttribute("aria-current").Should().Be("true");
        dots[1].HasAttribute("aria-current").Should().BeFalse();
    }

    [Fact]
    public void Dialog_Close_Button_Has_A_Full_Size_Target()
    {
        var cut = RenderComponent<StackDialog>(p => p.Add(d => d.IsOpen, true));
        cut.Find("button[aria-label=Close]").ClassList.Should().Contain("msb-target");
    }

    [Fact]
    public void AppBar_Marks_Itself_Sticky_So_Focus_Scrolls_Clear()
    {
        var cut = RenderComponent<StackAppBar>();
        cut.Find("header").HasAttribute("data-msb-sticky").Should().BeTrue();
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MyStackBlazor.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }
}
