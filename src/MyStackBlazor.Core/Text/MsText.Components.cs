namespace MyStackBlazor;

// Labels that only one or two components use: file manager, editors, pickers and media
// controls. Shared words such as Close and Next are in MsText.cs. MsDataGrid keeps its own GridLabels.
public sealed partial record MsText
{
    public string Alpha { get; init; } = "Alpha";
    public string CalendarKeyboardHelp { get; init; } = "Calendar. Use the arrow keys to move and Enter to select.";
    public string ClearAll { get; init; } = "Clear all";
    public string ClearColor { get; init; } = "Clear color";
    public string ClearFilter { get; init; } = "Clear filter";
    public string ClearSelection { get; init; } = "Clear selection";
    public string ClearSignature { get; init; } = "Clear signature";
    public string CloseFilters { get; init; } = "Close filters";
    public string ColorPickerView { get; init; } = "Color picker view";
    public string CopyMessage { get; init; } = "Copy message";
    public string DateOrTime { get; init; } = "Date or time";
    public string DecreaseValue { get; init; } = "Decrease value";
    public string EndDate { get; init; } = "End date";
    public string Files { get; init; } = "Files";
    public string FolderLocation { get; init; } = "Folder location";
    public string FolderTree { get; init; } = "Folder tree";
    public string Font { get; init; } = "Font";
    public string FontSize { get; init; } = "Font size";
    public string Format { get; init; } = "Format";
    public string Formatting { get; init; } = "Formatting";
    public string GoToNextPage { get; init; } = "Go to next page";
    public string GoToPreviousPage { get; init; } = "Go to previous page";
    public string GoUpOneFolder { get; init; } = "Go up one folder";
    public string GridView { get; init; } = "Grid view";
    public string Hex { get; init; } = "Hex";
    public string HtmlSource { get; init; } = "HTML source";
    public string Hue { get; init; } = "Hue";
    public string IncreaseValue { get; init; } = "Increase value";
    public string ListView { get; init; } = "List view";
    public string MarkdownFormatting { get; init; } = "Markdown formatting";
    public string MarkdownPreview { get; init; } = "Markdown preview";
    public string MaximizeSignature { get; init; } = "Maximize signature";
    public string MinimizeSignature { get; init; } = "Minimize signature";
    public string Opacity { get; init; } = "Opacity";
    public string OpenCalendar { get; init; } = "Open calendar";
    public string OpenDateAndTimePicker { get; init; } = "Open date and time picker";
    public string OpenOptions { get; init; } = "Open options";
    public string OpenTimeList { get; init; } = "Open time list";
    public string PeriodType { get; init; } = "Period type";
    public string PictureInPicture { get; init; } = "Picture in picture";
    public string Play { get; init; } = "Play";
    public string QuickSelectPeriod { get; init; } = "Quick select period";
    public string RemoveFilterRule { get; init; } = "Remove filter rule";
    public string RepeatOn { get; init; } = "Repeat on";
    public string SaturationAndBrightness { get; init; } = "Saturation and brightness";
    public string SearchFilesAndFolders { get; init; } = "Search files and folders";
    public string SearchTree { get; init; } = "Search tree";
    public string Seek { get; init; } = "Seek";
    public string SelectedFiles { get; init; } = "Selected files";
    public string SignatureEnlarged { get; init; } = "Signature (enlarged)";
    public string StartDate { get; init; } = "Start date";
    public string SwitchInputFormat { get; init; } = "Switch input format";
    public string Time { get; init; } = "Time";
    public string ToggleCaptions { get; init; } = "Toggle captions";
    public string ToggleList { get; init; } = "Toggle list";
    public string ViewHtml { get; init; } = "View HTML";
    public string ViewMode { get; init; } = "View mode";
    public string Views { get; init; } = "Views";
    public string Volume { get; init; } = "Volume";
}
