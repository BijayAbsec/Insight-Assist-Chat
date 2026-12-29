using System.Security.Claims;
using System.Text.Json;
using AIChatbot.Application.DTOs.Chat;
using AIChatbot.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIChatbot.API.Controllers;

[Authorize]
[ApiController]
[Route("api/chat")]
public sealed class ChatController : ControllerBase
{
    private readonly IChatService _chatService;

    public ChatController(IChatService chatService)
    {
        _chatService = chatService;
    }

    [HttpPost("conversations/{conversationId:int}/messages")]
    [ProducesResponseType(typeof(ChatResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> SendMessage(
        int conversationId,
        [FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        try
        {
            var response = await _chatService.SendAsync(
                userId, conversationId, request.Content, cancellationToken);
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Conversation not found." });
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "The local AI service is unavailable. Check that Ollama is running and phi3:mini is installed." });
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "Ollama took too long to respond. Try again or increase Ollama:TimeoutSeconds." });
        }
        catch (System.Text.Json.JsonException)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new { message = "Ollama returned an invalid response." });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new { message = ex.Message });
        }
    }

    [HttpPost("conversations/{conversationId:int}/messages/stream")]
    [Produces("text/event-stream")]
    public async Task StreamMessage(
        int conversationId,
        [FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = "text/event-stream";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";

        try
        {
            // Start the SSE response so failures can be reported as an error event.
            await Response.WriteAsync(": connected\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);

            await foreach (var chunk in _chatService
                .StreamAsync(userId, conversationId, request.Content, cancellationToken)
                .WithCancellation(cancellationToken))
            {
                var data = JsonSerializer.Serialize(chunk);
                await Response.WriteAsync($"data: {data}\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }

            await Response.WriteAsync("data: [DONE]\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The client disconnected or cancelled the request. Do not persist a partial assistant response.
        }
        catch (KeyNotFoundException)
        {
            await WriteStreamErrorAsync("Conversation not found.", cancellationToken);
        }
        catch (Exception)
        {
            await WriteStreamErrorAsync(
                "The local AI service failed. Check Ollama and try again.", cancellationToken);
        }
    }

    [HttpPost("conversations/{conversationId:int}/messages/{messageId:int}/edit/stream")]
    [Produces("text/event-stream")]
    public async Task EditMessageStream(
        int conversationId,
        int messageId,
        [FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = "text/event-stream";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";

        try
        {
            await Response.WriteAsync(": connected\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);

            await foreach (var chunk in _chatService
                .EditAndStreamAsync(userId, conversationId, messageId, request.Content, cancellationToken)
                .WithCancellation(cancellationToken))
            {
                var data = JsonSerializer.Serialize(chunk);
                await Response.WriteAsync($"data: {data}\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }

            await Response.WriteAsync("data: [DONE]\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The client disconnected or cancelled the request.
        }
        catch (KeyNotFoundException ex)
        {
            await WriteStreamErrorAsync(ex.Message, cancellationToken);
        }
        catch (ArgumentException ex)
        {
            await WriteStreamErrorAsync(ex.Message, cancellationToken);
        }
        catch (Exception)
        {
            await WriteStreamErrorAsync(
                "The local AI service failed while regenerating the edited message.", cancellationToken);
        }
    }

    private bool TryGetUserId(out int userId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private async Task WriteStreamErrorAsync(string message, CancellationToken cancellationToken)
    {
        if (Response.HasStarted)
        {
            var data = JsonSerializer.Serialize(new { error = message });
            await Response.WriteAsync($"event: error\ndata: {data}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }
}
