namespace MyStackBlazor;

/// <summary>
/// The words MyStackBlazor components use for their own controls: close buttons, previous and
/// next arrows, loading messages and landmark names. Screen readers announce most of these, so
/// they should be in the page's language.
/// </summary>
/// <remarks>
/// Components read this as a cascading value and fall back to <see cref="Default"/> (English).
/// Provide one for the whole app with
/// <c>builder.Services.AddCascadingValue(_ =&gt; new MsText { Close = "Fermer", ... });</c>,
/// for part of a page with <c>&lt;CascadingValue Value="@text" IsFixed="true"&gt;</c>,
/// or from .resx files with <c>AddMyStackBlazorLocalization()</c> in MyStackBlazor.Localization.
/// A component's own label parameter, such as <c>AriaLabel</c>, still wins.
/// </remarks>
public sealed partial record MsText
{
    /// <summary>The English text every component uses when no <see cref="MsText"/> is provided.</summary>
    public static MsText Default { get; } = new();

    public string Close { get; init; } = "Close";
    public string Clear { get; init; } = "Clear";
    public string Dismiss { get; init; } = "Dismiss";
    public string Search { get; init; } = "Search";

    public string Previous { get; init; } = "Previous";
    public string Next { get; init; } = "Next";
    public string PreviousSlide { get; init; } = "Previous slide";
    public string NextSlide { get; init; } = "Next slide";
    public string PreviousMonth { get; init; } = "Previous month";
    public string NextMonth { get; init; } = "Next month";
    public string PreviousYear { get; init; } = "Previous year";
    public string NextYear { get; init; } = "Next year";
    public string PreviousPeriod { get; init; } = "Previous period";
    public string NextPeriod { get; init; } = "Next period";

    public string Loading { get; init; } = "Loading";
    public string LoadingMore { get; init; } = "Loading more";
    public string Progress { get; init; } = "Progress";

    public string Notifications { get; init; } = "Notifications";
    public string Pagination { get; init; } = "Pagination";
    public string Breadcrumb { get; init; } = "Breadcrumb";
    public string OpensInNewTab { get; init; } = "(opens in a new tab)";

    public string ResizePanes { get; init; } = "Resize panes";
    public string ResizePanels { get; init; } = "Resize panels";

    public string CountryCode { get; init; } = "Country code";
    public string Results { get; init; } = "Results";
    public string Options { get; init; } = "Options";
}
