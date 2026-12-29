using System.Security.Claims;
using AIChatbot.Application.DTOs;
using AIChatbot.Application.Interfaces;
using AIChatbot.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIChatbot.API.Controllers;

[Authorize]
[ApiController]
[Route("api/conversations/{conversationId:int}/messages")]
public class MessagesController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public MessagesController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    public async Task<IActionResult> GetMessages(
        int conversationId,
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        var conversation = (await _unitOfWork.Repository<Conversation>()
            .FindAsync(x => x.Id == conversationId && x.UserId == userId,
                cancellationToken)).FirstOrDefault();

        if (conversation is null)
            return NotFound("Conversation not found.");

        if (conversation.ActiveBranchId is null)
            return Ok(Array.Empty<MessageResponse>());

        var messages = await _unitOfWork.Repository<Message>()
            .FindAsync(x => x.ConversationId == conversationId &&
                            x.BranchId == conversation.ActiveBranchId, cancellationToken);

        var response = messages
            .OrderBy(x => x.CreatedAt)
            .Select(x => new MessageResponse
            {
                Id = x.Id,
                ConversationId = x.ConversationId,
                BranchId = x.BranchId,
                Role = x.Role,
                Content = x.Content,
                CreatedAt = x.CreatedAt
            });

        return Ok(response);
    }
}
