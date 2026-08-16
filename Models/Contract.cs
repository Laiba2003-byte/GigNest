namespace WorkHive.Models;

public class Contract
{
    public int ContractId { get; set; }
    public int JobId { get; set; }
    public int ApplicationId { get; set; }
    public int ClientId { get; set; }
    public int FreelancerId { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string JobTitle { get; set; } = string.Empty;
}
