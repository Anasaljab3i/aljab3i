namespace ExpressBooks.Shared.UI;

public class CompanyInfo
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public string BusinessType { get; set; } = string.Empty;
    public int WorkspaceTabIndex { get; set; } = 0;
    public DateTime LastOpened { get; set; } = DateTime.MinValue;
    public bool IsRecent { get; set; } = false;
}
