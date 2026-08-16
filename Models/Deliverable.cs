namespace WorkHive.Models;

public class Deliverable
{
    public int DeliverableId { get; set; }
    public int MilestoneId { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public DateTime SubmittedAt { get; set; }
}
