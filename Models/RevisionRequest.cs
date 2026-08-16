namespace WorkHive.Models;

public class RevisionRequest
{
    public int RevisionRequestId { get; set; }
    public int MilestoneId { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsResolved { get; set; }
}
