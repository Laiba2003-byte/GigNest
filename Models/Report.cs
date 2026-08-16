namespace WorkHive.Models;

public class Report
{
    public int ReportId { get; set; }
    public int ReporterId { get; set; }
    public int? ReportedUserId { get; set; }
    public int? JobId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = "Open";
    public DateTime CreatedAt { get; set; }
}
