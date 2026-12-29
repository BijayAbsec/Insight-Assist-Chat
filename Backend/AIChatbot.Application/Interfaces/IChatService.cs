using AIChatbot.Application.DTOs.Chat;

namespace AIChatbot.Application.Interfaces;

public interface IChatService
{
    Task<ChatResponse> SendAsync(
        int userId,
        int conversationId,
        string content,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<string> EditAndStreamAsync(
        int userId,
        int conversationId,
        int messageId,
        string content,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<string> StreamAsync(
        int userId,
        int conversationId,
        string content,
        CancellationToken cancellationToken = default);
}
