namespace MyStackBlazor.DataGrid.Models;

public record GridLabels(
    string SearchPlaceholder = "Search…",
    string AddRowText = "Add Row",
    string ColumnsText = "Columns",
    string ExportText = "Export",
    string NoResultsText = "No results found",
    string ShowRowsWhereText = "Show rows where:",
    string RowsPerPageText = "Rows per page",
    string ViewsText = "Views",
    string SaveViewText = "Save view",
    string ViewNamePlaceholder = "View name…",
    string NoSavedViewsText = "No saved views")
{
    /// <summary>Screen reader name of each row's selection checkbox.</summary>
    public string SelectRowText { get; init; } = "Select row";

    public static readonly GridLabels Default = new();
}
