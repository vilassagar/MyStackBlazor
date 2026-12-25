using System.Text;
using System.Text.Json;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace MyStackBlazor.E2ETests;

/// <summary>
/// Scans every demo page with axe-core for WCAG 2.0, 2.1 and 2.2 A and AA rules, in light and
/// dark themes. Axe finds roughly the static half of WCAG (names, roles, contrast, ARIA validity);
/// the keyboard tests next to this file cover behaviour.
/// </summary>
/// <remarks>
/// By default the scan only reports: each page's results go to the CI job summary and to
/// TestResults/axe as JSON. Set A11Y_FAIL_ON to a list of impacts, such as "critical,serious",
/// to fail the build on violations of that impact.
/// </remarks>
public class AxeScanTests : PageTest
{
    private static readonly string[] DemoPages =
    [
        "/", "/blocks", "/calendar", "/chat", "/common", "/data", "/feedback", "/forms",
        "/layout", "/media", "/navigation", "/new", "/overlays", "/pivot-grid", "/templates",
    ];

    private static readonly string[] Themes = ["light", "dark"];

    private static Uri BaseUrl => new(Environment.GetEnvironmentVariable("DEMO_BASE_URL") ?? "http://127.0.0.1:5080/");

    private static HashSet<string> FailOn =>
        (Environment.GetEnvironmentVariable("A11Y_FAIL_ON") ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => s.ToLowerInvariant())
            .ToHashSet();

    public static IEnumerable<TestCaseData> Cases() =>
        from path in DemoPages
        from theme in Themes
        select new TestCaseData(path, theme).SetName($"Axe {theme} {path}");

    [TestCaseSource(nameof(Cases))]
    public async Task Demo_Page_Meets_Wcag_AA(string path, string theme)
    {
        await Page.EmulateMediaAsync(new() { ColorScheme = theme == "dark" ? ColorScheme.Dark : ColorScheme.Light });
        await Page.GotoAsync(new Uri(BaseUrl, path).AbsoluteUri);
        // The demo is Blazor WebAssembly: wait until the layout replaces the loading spinner.
        await Page.Locator("main").WaitForAsync(new() { Timeout = 30_000 });
        await Page.WaitForTimeoutAsync(300);

        var result = await Page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions { Type = "tag", Values = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"] },
            ResultTypes = [ResultType.Violations],
        });

        Report(path, theme, result);

        var failOn = FailOn;
        var blocking = result.Violations.Where(v => failOn.Contains(v.Impact?.ToLowerInvariant() ?? "")).ToList();
        Assert.That(blocking, Is.Empty, Describe(path, theme, blocking));
    }

    private static string Describe(string path, string theme, IEnumerable<AxeResultItem> items)
    {
        var sb = new StringBuilder($"{path} ({theme}):");
        foreach (var v in items)
        {
            sb.Append($"\n- {v.Impact} {v.Id}: {v.Help} ({v.Nodes.Count()} element(s)) {v.HelpUrl}");
            foreach (var node in v.Nodes.Take(3)) sb.Append($"\n    {node.Target}");
        }
        return sb.ToString();
    }

    private static readonly object ReportLock = new();

    private static void Report(string path, string theme, AxeResult result)
    {
        var summary = !result.Violations.Any()
            ? $"| `{path}` | {theme} | 0 | |"
            : $"| `{path}` | {theme} | {result.Violations.Sum(v => v.Nodes.Count())} | " +
              string.Join(", ", result.Violations.OrderBy(v => Rank(v.Impact)).Select(v => $"{v.Impact} `{v.Id}` ({v.Nodes.Count()})")) + " |";

        TestContext.Out.WriteLine(Describe(path, theme, result.Violations));

        lock (ReportLock)
        {
            if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } stepSummary)
            {
                if (!File.Exists(stepSummary) || !File.ReadAllText(stepSummary).Contains("### Axe scan of the demo pages"))
                    File.AppendAllText(stepSummary,
                        "\n### Axe scan of the demo pages\n\n| Page | Theme | Elements | Violations by rule |\n|---|---|---|---|\n");
                File.AppendAllText(stepSummary, summary + "\n");
            }

            if (Environment.GetEnvironmentVariable("AXE_REPORT_DIR") is { Length: > 0 } dir)
            {
                Directory.CreateDirectory(dir);
                var name = (path == "/" ? "home" : path.Trim('/').Replace('/', '-')) + $"-{theme}.json";
                var data = result.Violations.Select(v => new
                {
                    v.Id, v.Impact, v.Help, v.HelpUrl,
                    Targets = v.Nodes.Select(n => n.Target?.ToString()).ToArray(),
                });
                File.WriteAllText(Path.Combine(dir, name), JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
            }
        }
    }

    private static int Rank(string? impact) => impact switch
    {
        "critical" => 0, "serious" => 1, "moderate" => 2, "minor" => 3, _ => 4,
    };
}
