using System.ComponentModel.DataAnnotations;

namespace AIChatbot.Application.DTOs;

public class CreateConversationRequest
{
    [StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = "New Conversation";
}
