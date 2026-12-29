using System.Runtime.CompilerServices;
using AIChatbot.Application.DTOs;
using AIChatbot.Application.DTOs.Chat;
using AIChatbot.Application.Interfaces;
using AIChatbot.Domain.Entities;

namespace AIChatbot.Application.Services;

public sealed class ChatService : IChatService
{
    private const int MaxHistoryMessages = 20;
    private const string SystemPrompt =
        "You are a helpful, accurate customer support assistant. " +
        "Be clear and concise. If you do not know an answer, say so rather than inventing details.";

    private readonly IUnitOfWork _unitOfWork;
    private readonly IOllamaService _ollamaService;

    public ChatService(IUnitOfWork unitOfWork, IOllamaService ollamaService)
    {
        _unitOfWork = unitOfWork;
        _ollamaService = ollamaService;
    }

    public async Task<ChatResponse> SendAsync(
        int userId,
        int conversationId,
        string content,
        CancellationToken cancellationToken = default)
    {
        var prepared = await SaveUserMessageAndGetHistoryAsync(
            userId, conversationId, content, cancellationToken);

        var assistantContent = await _ollamaService.GenerateAsync(
            prepared.History, cancellationToken);

        if (string.IsNullOrWhiteSpace(assistantContent))
            throw new InvalidOperationException("Ollama returned an empty response.");

        var assistantMessage = new Message
        {
            ConversationId = conversationId,
            BranchId = prepared.Conversation.ActiveBranchId ?? throw new InvalidOperationException("Conversation branch is not initialized."),
            Role = "Assistant",
            Content = assistantContent.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Message>().AddAsync(
            assistantMessage, cancellationToken);

        prepared.Conversation.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Repository<Conversation>().Update(prepared.Conversation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ChatResponse
        {
            ConversationId = conversationId,
            UserMessage = ToResponse(prepared.UserMessage),
            AssistantMessage = ToResponse(assistantMessage)
        };
    }

    public async IAsyncEnumerable<string> StreamAsync(
        int userId,
        int conversationId,
        string content,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var prepared = await SaveUserMessageAndGetHistoryAsync(
            userId, conversationId, content, cancellationToken);

        var fullResponse = new System.Text.StringBuilder();

        await foreach (var chunk in _ollamaService
            .StreamAsync(prepared.History, cancellationToken)
            .WithCancellation(cancellationToken))
        {
            if (string.IsNullOrEmpty(chunk))
                continue;

            fullResponse.Append(chunk);
            yield return chunk;
        }

        var assistantContent = fullResponse.ToString().Trim();
        if (string.IsNullOrWhiteSpace(assistantContent))
            throw new InvalidOperationException("Ollama returned an empty response.");

        var assistantMessage = new Message
        {
            ConversationId = conversationId,
            BranchId = prepared.Conversation.ActiveBranchId ?? throw new InvalidOperationException("Conversation branch is not initialized."),
            Role = "Assistant",
            Content = assistantContent,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Message>().AddAsync(
            assistantMessage, cancellationToken);

        prepared.Conversation.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Repository<Conversation>().Update(prepared.Conversation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async IAsyncEnumerable<string> EditAndStreamAsync(
        int userId, int conversationId, int messageId, string content,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var normalizedContent = content?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedContent))
            throw new ArgumentException("Message content is required.", nameof(content));
        if (normalizedContent.Length > 4000)
            throw new ArgumentException("Message content cannot exceed 4,000 characters.", nameof(content));

        var conversation = (await _unitOfWork.Repository<Conversation>()
            .FindAsync(x => x.Id == conversationId && x.UserId == userId && x.IsActive,
                cancellationToken)).FirstOrDefault();
        if (conversation is null) throw new KeyNotFoundException("Conversation not found.");

        var activeBranchId = conversation.ActiveBranchId;
        if (activeBranchId is null) throw new InvalidOperationException("Conversation branch is not initialized.");

        var messages = (await _unitOfWork.Repository<Message>()
            .FindAsync(x => x.ConversationId == conversationId && x.BranchId == activeBranchId,
                cancellationToken)).OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).ToList();

        var edited = messages.FirstOrDefault(x => x.Id == messageId &&
            x.Role.Equals("User", StringComparison.OrdinalIgnoreCase));
        if (edited is null) throw new KeyNotFoundException("User message not found in the active branch.");

        // Fork the conversation: copy the prefix into a new branch and leave the old branch untouched.
        var branch = new ConversationBranch
        {
            ConversationId = conversationId,
            ParentBranchId = activeBranchId,
            ForkedFromMessageId = messageId,
            Label = "Edited version",
            CreatedAt = DateTime.UtcNow
        };
        await _unitOfWork.Repository<ConversationBranch>().AddAsync(branch, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var source in messages.Where(x =>
            x.CreatedAt < edited.CreatedAt || (x.CreatedAt == edited.CreatedAt && x.Id <= edited.Id)))
        {
            var copy = new Message
            {
                ConversationId = conversationId,
                BranchId = branch.Id,
                Role = source.Role,
                Content = source.Id == edited.Id ? normalizedContent : source.Content,
                CreatedAt = source.CreatedAt,
                TokenCount = source.TokenCount
            };
            await _unitOfWork.Repository<Message>().AddAsync(copy, cancellationToken);
        }

        conversation.ActiveBranchId = branch.Id;
        conversation.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Repository<Conversation>().Update(conversation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var history = messages.Where(x =>
                x.CreatedAt < edited.CreatedAt || (x.CreatedAt == edited.CreatedAt && x.Id <= edited.Id))
            .Select(x => new ChatPromptMessage
            {
                Role = x.Role.Equals("User", StringComparison.OrdinalIgnoreCase) ? "user" : "assistant",
                Content = x.Id == edited.Id ? normalizedContent : x.Content
            }).TakeLast(MaxHistoryMessages).ToList();

        var prompt = new List<ChatPromptMessage> { new() { Role = "system", Content = SystemPrompt } };
        prompt.AddRange(history);

        var fullResponse = new System.Text.StringBuilder();
        await foreach (var chunk in _ollamaService.StreamAsync(prompt, cancellationToken)
            .WithCancellation(cancellationToken))
        {
            if (string.IsNullOrEmpty(chunk)) continue;
            fullResponse.Append(chunk);
            yield return chunk;
        }

        var assistantContent = fullResponse.ToString().Trim();
        if (string.IsNullOrWhiteSpace(assistantContent))
            throw new InvalidOperationException("Ollama returned an empty response.");

        await _unitOfWork.Repository<Message>().AddAsync(new Message
        {
            ConversationId = conversationId,
            BranchId = branch.Id,
            Role = "Assistant",
            Content = assistantContent,
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        conversation.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Repository<Conversation>().Update(conversation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<PreparedChat> SaveUserMessageAndGetHistoryAsync(
        int userId,
        int conversationId,
        string content,
        CancellationToken cancellationToken)
    {
        var normalizedContent = content?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedContent))
            throw new ArgumentException("Message content is required.", nameof(content));

        if (normalizedContent.Length > 4000)
            throw new ArgumentException("Message content cannot exceed 4,000 characters.", nameof(content));

        var conversation = (await _unitOfWork.Repository<Conversation>()
            .FindAsync(x => x.Id == conversationId &&
                            x.UserId == userId &&
                            x.IsActive,
                cancellationToken)).FirstOrDefault();

        if (conversation is null)
            throw new KeyNotFoundException("Conversation not found.");

        var userMessage = new Message
        {
            ConversationId = conversationId,
            BranchId = conversation.ActiveBranchId ?? throw new InvalidOperationException("Conversation branch is not initialized."),
            Role = "User",
            Content = normalizedContent,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Message>().AddAsync(
            userMessage, cancellationToken);

        conversation.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Repository<Conversation>().Update(conversation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var storedMessages = await _unitOfWork.Repository<Message>()
            .FindAsync(x => x.ConversationId == conversationId && x.BranchId == conversation.ActiveBranchId, cancellationToken);

        var history = storedMessages
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Take(MaxHistoryMessages)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Where(x => x.Role.Equals("User", StringComparison.OrdinalIgnoreCase) ||
                        x.Role.Equals("Assistant", StringComparison.OrdinalIgnoreCase))
            .Select(x => new ChatPromptMessage
            {
                Role = x.Role.Equals("User", StringComparison.OrdinalIgnoreCase)
                    ? "user"
                    : "assistant",
                Content = x.Content
            })
            .ToList();

        var prompt = new List<ChatPromptMessage>
        {
            new() { Role = "system", Content = SystemPrompt }
        };
        prompt.AddRange(history);

        return new PreparedChat(conversation, userMessage, prompt);
    }

    private static MessageResponse ToResponse(Message message) => new()
    {
        Id = message.Id,
        ConversationId = message.ConversationId,
        BranchId = message.BranchId,
        Role = message.Role,
        Content = message.Content,
        CreatedAt = message.CreatedAt
    };

    private sealed record PreparedChat(
        Conversation Conversation,
        Message UserMessage,
        IReadOnlyList<ChatPromptMessage> History);
}
