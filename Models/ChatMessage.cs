namespace WorkHive.Models;

public class ChatMessage
{
    public int MessageId { get; set; }
    public int ContractId { get; set; }
    public int SenderId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
}
