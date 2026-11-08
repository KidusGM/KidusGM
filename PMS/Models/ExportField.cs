namespace PMS.Models;

public class ExportField
{
    public string Key { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string SourceTable { get; set; } = string.Empty;

    public string SourceColumn { get; set; } = string.Empty;

    public string Group { get; set; } = string.Empty;
}