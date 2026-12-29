using Microsoft.Extensions.Configuration;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using AIChatbot.Application.DTOs.Chat;
using AIChatbot.Application.Interfaces;

namespace AIChatbot.Infrastructure.AI;

public sealed class OllamaService : IOllamaService
{
    private readonly HttpClient _httpClient;
    private readonly string _model;

    public OllamaService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _model = configuration["Ollama:Model"] ?? "phi3:mini";
    }

    public async Task<string> GenerateAsync(
        IReadOnlyList<ChatPromptMessage> messages,
        CancellationToken cancellationToken = default)
    {
        var requestBody = new
        {
            model = _model,
            messages = messages.Select(x => new { role = x.Role, content = x.Content }),
            stream = false
        };

        using var response = await _httpClient.PostAsJsonAsync(
            "api/chat", requestBody, cancellationToken);

        if (!response.IsSuccessStatusCode)
            await ThrowOllamaErrorAsync(response, cancellationToken);

        var result = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(
            cancellationToken: cancellationToken);

        return result?.Message?.Content ?? string.Empty;
    }

    public async IAsyncEnumerable<string> StreamAsync(
        IReadOnlyList<ChatPromptMessage> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var requestBody = new
        {
            model = _model,
            messages = messages.Select(x => new { role = x.Role, content = x.Content }),
            stream = true
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/chat")
        {
            Content = JsonContent.Create(requestBody)
        };

        using var response = await _httpClient.SendAsync(
            request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        if (!response.IsSuccessStatusCode)
            await ThrowOllamaErrorAsync(response, cancellationToken);

        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(responseStream);

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(line))
                continue;

            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;

            if (root.TryGetProperty("error", out var errorElement))
                throw new HttpRequestException($"Ollama error: {errorElement.GetString()}");

            if (root.TryGetProperty("message", out var messageElement) &&
                messageElement.TryGetProperty("content", out var contentElement))
            {
                var content = contentElement.GetString();
                if (!string.IsNullOrEmpty(content))
                    yield return content;
            }

            if (root.TryGetProperty("done", out var doneElement) &&
                doneElement.ValueKind == JsonValueKind.True)
                yield break;
        }
    }

    private static async Task ThrowOllamaErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var detail = await response.Content.ReadAsStringAsync(cancellationToken);
        var statusCode = response.StatusCode;
        var message = string.IsNullOrWhiteSpace(detail)
            ? $"Ollama returned HTTP {(int)statusCode}."
            : $"Ollama returned HTTP {(int)statusCode}: {detail}";

        throw new HttpRequestException(message, null, statusCode);
    }

    private sealed class OllamaChatResponse
    {
        public OllamaMessage? Message { get; set; }
    }

    private sealed class OllamaMessage
    {
        public string? Role { get; set; }
        public string? Content { get; set; }
    }
}
