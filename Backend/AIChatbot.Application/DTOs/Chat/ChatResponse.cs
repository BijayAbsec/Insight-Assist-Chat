using AIChatbot.Application.DTOs;

namespace AIChatbot.Application.DTOs.Chat;

public sealed class ChatResponse
{
    public int ConversationId { get; set; }
    public MessageResponse UserMessage { get; set; } = new();
    public MessageResponse AssistantMessage { get; set; } = new();
}
