using AIChatbot.Application.DTOs.Chat;

namespace AIChatbot.Application.Interfaces;

public interface IOllamaService
{
    Task<string> GenerateAsync(
        IReadOnlyList<ChatPromptMessage> messages,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<string> StreamAsync(
        IReadOnlyList<ChatPromptMessage> messages,
        CancellationToken cancellationToken = default);
}
