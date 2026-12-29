namespace AIChatbot.Domain.Entities;

public class ConversationBranch
{
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public int? ParentBranchId { get; set; }
    public int? ForkedFromMessageId { get; set; }
    public string Label { get; set; } = "Original";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Conversation Conversation { get; set; } = null!;
}
