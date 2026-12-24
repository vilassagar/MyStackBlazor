namespace MyStackBlazor.UnitTests.Components;

// Keyboard focus must stay visible, including in Windows high contrast
// (forced-colors) mode, where box-shadow rings are removed (WCAG 2.4.7).
// Tailwind v4's `outline-none` sets outline-style:none and hides focus there;
// `outline-hidden` keeps a transparent outline that forced colors repaints.
public class FocusVisibilityTests : TestContext
{
    [Fact]
    public void No_Component_Uses_OutlineNone()
    {
        var src = Path.Combine(FindRepoRoot(), "src");
        var offenders = Directory
            .EnumerateFiles(src, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".razor") || f.EndsWith(".cs"))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(f => File.ReadAllText(f).Contains("outline-none"))
            .Select(f => Path.GetRelativePath(src, f))
            .ToList();

        offenders.Should().BeEmpty("use outline-hidden so focus shows in forced-colors mode");
    }

    [Fact]
    public void Base_Styles_Provide_A_FocusVisible_Fallback()
    {
        var css = File.ReadAllText(Path.Combine(FindRepoRoot(), "src", "MyStackBlazor", "tailwind", "input.css"));
        css.Should().Contain(":focus-visible");
        css.Should().Contain("outline: 2px solid var(--color-ring)");
    }

    [Fact]
    public void Button_Hides_Outline_Only_Outside_Forced_Colors()
    {
        var cut = RenderComponent<Button>(p => p.AddChildContent("Save"));
        var cls = cut.Find("button").GetAttribute("class");

        cls.Should().Contain("focus-visible:outline-hidden");
        cls.Should().NotContain("outline-none");
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MyStackBlazor.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }
}
