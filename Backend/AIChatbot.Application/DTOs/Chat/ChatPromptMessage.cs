namespace AIChatbot.Application.DTOs.Chat;

// Message shape sent to the local Ollama chat endpoint.
public sealed class ChatPromptMessage
{
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
