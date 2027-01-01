using System.Text.RegularExpressions;
using MyStackBlazor.Components.Blocks.Landing;
using MyStackBlazor.Components.Chat;
using MyStackBlazor.Components.Data;
using MyStackBlazor.Components.Form;
using MyStackBlazor.Components.Layout;
using MyStackBlazor.Components.Navigation;

namespace MyStackBlazor.UnitTests.Components;

/// <summary>Guards the fixes for axe's "serious" rules: contrast, names, target size and keyboard scrolling.</summary>
public class SeriousA11yTests : TestContext
{
    private static readonly string[] Fruits = ["Apple", "Banana", "Cherry"];

    public SeriousA11yTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    // ── Contrast ─────────────────────────────────────────────────────────────
    [Theory]
    [InlineData("#1d4ed8", "text-white")]
    [InlineData("#fff", "text-black")]
    [InlineData("#f59e0b", "text-black")]
    [InlineData("#6366f1", "text-black")]           // white is 4.46:1, just short
    [InlineData("#F59E0BFF", "text-black")]
    [InlineData("rgb(245, 158, 11)", "text-black")]
    [InlineData("rgb(0 0 0 / 50%)", "text-white")]
    [InlineData("var(--brand)", "text-white")]      // can't be measured: unchanged
    [InlineData("#12", "text-white")]
    [InlineData(null, "text-white")]
    public void Text_on_a_chosen_colour_is_readable(string? background, string expected) =>
        ContrastText.ClassFor(background).Should().Be(expected);

    [Theory]
    // Light theme
    [InlineData("light", "muted-foreground", "background")]
    [InlineData("light", "muted-foreground", "muted")]
    [InlineData("light", "muted-foreground", "accent")]
    [InlineData("light", "primary-foreground", "primary")]
    [InlineData("light", "primary", "accent")]
    [InlineData("light", "destructive-foreground", "destructive")]
    [InlineData("light", "destructive", "background")]
    // Dark theme
    [InlineData("dark", "muted-foreground", "background")]
    [InlineData("dark", "muted-foreground", "muted")]
    [InlineData("dark", "muted-foreground", "accent")]
    [InlineData("dark", "primary-foreground", "primary")]
    [InlineData("dark", "destructive-foreground", "destructive")]
    [InlineData("dark", "primary-foreground", "destructive")]
    [InlineData("dark", "destructive", "background")]
    [InlineData("dark", "destructive", "card")]
    public void Theme_colours_meet_AA_contrast(string theme, string text, string background) =>
        Contrast(Token(theme, text), Token(theme, background)).Should().BeGreaterThanOrEqualTo(4.5);

    [Theory]
    [InlineData("light", "primary")]
    [InlineData("light", "destructive")]
    [InlineData("dark", "primary")]
    [InlineData("dark", "destructive")]
    public void Coloured_text_is_readable_on_a_light_tint_of_itself(string theme, string color)
    {
        // bg-primary/10 text-primary and bg-destructive/15 text-destructive are used all over the library.
        var (c, page) = (Token(theme, color), Token(theme, "background"));
        double Mix(double a, double b) => a * 0.15 + b * 0.85;
        Contrast(c, (Mix(c.R, page.R), Mix(c.G, page.G), Mix(c.B, page.B))).Should().BeGreaterThanOrEqualTo(4.5);
    }

    [Fact]
    public void Selected_outline_button_uses_only_its_selected_colours()
    {
        var classes = RenderComponent<StackButtonGroup>(p => p
                .Add(x => x.FillMode, ButtonGroupTheme.FillMode.Outline)
                .Add(x => x.ThemeColor, ButtonGroupTheme.ThemeColor.Primary)
                .AddChildContent<StackButtonGroupToggleButton>(b => b.Add(x => x.Selected, true).AddChildContent("On")))
            .Find("button").ClassList;

        classes.Should().Contain("bg-primary").And.Contain("text-primary-foreground");
        classes.Should().NotContain("bg-transparent").And.NotContain("text-primary");
    }

    // ── Names ────────────────────────────────────────────────────────────────
    [Fact]
    public void Progress_bars_always_have_a_name()
    {
        RenderComponent<StackProgress>().Find("[role=progressbar]").GetAttribute("aria-label").Should().Be("Progress");
        RenderComponent<StackProgress>(p => p.Add(x => x.Variant, "circular")).Find("[role=progressbar]").GetAttribute("aria-label").Should().Be("Progress");
        RenderComponent<StackChunkProgressBar>().Find("[role=progressbar]").GetAttribute("aria-label").Should().Be("Progress");
        RenderComponent<StackProgress>(p => p.Add(x => x.AriaLabel, "Upload")).Find("[role=progressbar]").GetAttribute("aria-label").Should().Be("Upload");
        RenderComponent<StackChunkProgressBar>(p => p.AddUnmatched("aria-label", "Steps")).Find("[role=progressbar]").GetAttribute("aria-label").Should().Be("Steps");
    }

    [Fact]
    public void Drop_down_list_is_named_by_its_default_text()
    {
        RenderComponent<StackDropDownList<string, string>>(p => p.Add(x => x.Data, Fruits).Add(x => x.DefaultText, "Pick a fruit"))
            .Find("[role=combobox]").GetAttribute("aria-label").Should().Be("Pick a fruit");

        RenderComponent<StackDropDownList<string, string>>(p => p.Add(x => x.Data, Fruits).Add(x => x.DefaultText, "Pick").Add(x => x.AriaLabelledBy, "lbl"))
            .Find("[role=combobox]").HasAttribute("aria-label").Should().BeFalse();
    }

    private enum Plan { Free, Paid }
    private sealed class Account { public Plan Plan { get; set; } }

    [Fact]
    public void Generated_form_drop_down_is_named_by_its_field() =>
        RenderComponent<StackForm>(p => p.Add(x => x.Model, new Account()))
            .Find("[role=combobox]").GetAttribute("aria-label").Should().Be("Plan");

    [Fact]
    public void Contact_details_are_a_list()
    {
        var cut = RenderComponent<StackContactFormBlock>();
        cut.FindAll("dl").Should().BeEmpty();
        cut.FindAll("ul > li").Should().NotBeEmpty();
    }

    // ── Keyboard ─────────────────────────────────────────────────────────────
    [Fact]
    public void Scrolling_areas_can_be_reached_from_the_keyboard()
    {
        RenderComponent<StackScrollArea>().Find(".overflow-auto").GetAttribute("tabindex").Should().Be("0");
        RenderComponent<StackChatMessageList>().Find(".overflow-y-auto").GetAttribute("tabindex").Should().Be("0");
        RenderComponent<StackListView<string>>(p => p.Add(x => x.Items, Fruits).Add(x => x.Height, "50px")).Find(".overflow-auto").GetAttribute("tabindex").Should().Be("0");
        RenderComponent<StackListView<string>>(p => p.Add(x => x.Items, Fruits)).Find(".overflow-auto").HasAttribute("tabindex").Should().BeFalse();
    }

    [Fact]
    public void List_box_picks_options_with_the_keyboard()
    {
        string? picked = null;
        var cut = RenderComponent<StackListBox<string>>(p => p.Add(x => x.Items, Fruits).Add(x => x.ValueChanged, v => picked = v));
        var list = cut.Find("[role=listbox]");
        list.GetAttribute("tabindex").Should().Be("0");
        list.GetAttribute("aria-label").Should().Be("Options");

        list.Focus();
        list.KeyDown("ArrowDown");
        cut.Find("[role=listbox]").GetAttribute("aria-activedescendant").Should().Be(cut.FindAll("[role=option]")[1].Id);
        picked.Should().BeNull("moving does not choose");
        list.KeyDown(" ");
        picked.Should().Be("Banana");
        cut.FindAll("[role=option]")[1].GetAttribute("aria-selected").Should().Be("true");

        list.KeyDown("End");
        list.KeyDown("ArrowDown");   // stays on the last option
        list.KeyDown("Enter");
        picked.Should().Be("Cherry");
        list.KeyDown("Home");
        list.KeyDown("Enter");
        picked.Should().Be("Apple");
    }

    [Fact]
    public void Multi_select_list_box_toggles_options_with_the_keyboard()
    {
        IList<string>? picked = null;
        var cut = RenderComponent<StackListBox<string>>(p => p
            .Add(x => x.Items, Fruits).Add(x => x.MultiSelect, true).Add(x => x.SelectedItems, new List<string> { "Banana" })
            .Add(x => x.SelectedItemsChanged, v => picked = v));
        var list = cut.Find("[role=listbox]");
        list.GetAttribute("aria-multiselectable").Should().Be("true");

        list.KeyDown(" ");           // starts on the first selected option
        picked.Should().BeEmpty();
        list.KeyDown("ArrowDown");
        list.KeyDown(" ");
        picked.Should().Equal("Cherry");
    }

    [Fact]
    public void Empty_list_box_ignores_keys()
    {
        var cut = RenderComponent<StackListBox<string>>();
        cut.Invoking(c => c.Find("[role=listbox]").KeyDown("ArrowDown")).Should().NotThrow();
    }

    // ── Theme tokens, read from the CSS source ───────────────────────────────
    private static readonly string Css = ReadCss();

    private static string ReadCss()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MyStackBlazor.slnx"))) dir = dir.Parent;
        return File.ReadAllText(Path.Combine(dir!.FullName, "src", "MyStackBlazor", "tailwind", "input.css"));
    }

    private static (double R, double G, double B) Token(string theme, string name)
    {
        var block = theme == "dark" ? Css[Css.IndexOf("\n.dark,", StringComparison.Ordinal)..] : Css[Css.IndexOf("@theme {", StringComparison.Ordinal)..];
        var m = Regex.Match(block, $@"--color-{name}:\s*hsl\(([\d.]+) ([\d.]+)% ([\d.]+)%\)");
        m.Success.Should().BeTrue($"--color-{name} should be in the {theme} theme");
        double V(int i) => double.Parse(m.Groups[i].Value, System.Globalization.CultureInfo.InvariantCulture);
        var (h, s, l) = (V(1), V(2) / 100, V(3) / 100);
        double F(double n)
        {
            var k = (n + h / 30) % 12;
            return l - s * Math.Min(l, 1 - l) * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1));
        }
        return (F(0), F(8), F(4));
    }

    private static double Contrast((double R, double G, double B) a, (double R, double G, double B) b)
    {
        static double Lin(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        static double Lum((double R, double G, double B) c) => 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
        var (x, y) = (Lum(a), Lum(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }
}
