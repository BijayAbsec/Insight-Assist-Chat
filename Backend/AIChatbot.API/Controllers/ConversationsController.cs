using System.Security.Claims;
using AIChatbot.Application.DTOs;
using AIChatbot.Application.Interfaces;
using AIChatbot.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIChatbot.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ConversationsController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public ConversationsController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : null;

    // GET: api/conversations
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        if (CurrentUserId is not int userId)
            return Unauthorized();

        var conversations = await _unitOfWork.Repository<Conversation>()
            .FindAsync(x => x.UserId == userId && x.IsActive, cancellationToken);

        var response = conversations
            .OrderByDescending(x => x.UpdatedAt ?? x.CreatedAt)
            .Select(x => new ConversationResponse
            {
                Id = x.Id,
                UserId = x.UserId,
                Title = x.Title,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
                ActiveBranchId = x.ActiveBranchId
            });

        return Ok(response);
    }

    // GET: api/conversations/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        if (CurrentUserId is not int userId)
            return Unauthorized();

        var conversation = await _unitOfWork.Repository<Conversation>()
            .FindAsync(x => x.Id == id && x.UserId == userId && x.IsActive,
                cancellationToken);

        var item = conversation.FirstOrDefault();
        if (item is null)
            return NotFound("Conversation not found.");

        var response = new ConversationResponse
        {
            Id = item.Id,
            UserId = item.UserId,
            Title = item.Title,
            CreatedAt = item.CreatedAt,
            UpdatedAt = item.UpdatedAt,
            ActiveBranchId = item.ActiveBranchId
        };

        return Ok(response);
    }

    // POST: api/conversations
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateConversationRequest request,
        CancellationToken cancellationToken)
    {
        if (CurrentUserId is not int userId)
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Title))
            return BadRequest("Conversation title is required.");

        var user = await _unitOfWork.Repository<User>()
            .GetByIdAsync(userId, cancellationToken);

        if (user is null || !user.IsActive)
            return Unauthorized();

        var conversation = new Conversation
        {
            UserId = userId,
            Title = request.Title.Trim()
        };

        await _unitOfWork.Repository<Conversation>().AddAsync(conversation, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var originalBranch = new ConversationBranch
        {
            ConversationId = conversation.Id,
            Label = "Original",
            CreatedAt = DateTime.UtcNow
        };
        await _unitOfWork.Repository<ConversationBranch>().AddAsync(originalBranch, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        conversation.ActiveBranchId = originalBranch.Id;
        _unitOfWork.Repository<Conversation>().Update(conversation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var response = new ConversationResponse
        {
            Id = conversation.Id,
            UserId = conversation.UserId,
            Title = conversation.Title,
            CreatedAt = conversation.CreatedAt,
            ActiveBranchId = conversation.ActiveBranchId
        };

        return CreatedAtAction(nameof(GetById),
            new { id = conversation.Id }, response);
    }

    // PUT: api/conversations/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Rename(
        int id,
        [FromBody] UpdateConversationRequest request,
        CancellationToken cancellationToken)
    {
        if (CurrentUserId is not int userId)
            return Unauthorized();

        var title = request.Title?.Trim();
        if (string.IsNullOrWhiteSpace(title))
            return BadRequest(new { message = "Conversation title is required." });

        if (title.Length > 200)
            return BadRequest(new { message = "Conversation title cannot exceed 200 characters." });

        var conversation = (await _unitOfWork.Repository<Conversation>()
            .FindAsync(x => x.Id == id && x.UserId == userId && x.IsActive,
                cancellationToken)).FirstOrDefault();

        if (conversation is null)
            return NotFound(new { message = "Conversation not found." });

        conversation.Title = title;
        conversation.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Repository<Conversation>().Update(conversation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(new ConversationResponse
        {
            Id = conversation.Id,
            UserId = conversation.UserId,
            Title = conversation.Title,
            CreatedAt = conversation.CreatedAt,
            UpdatedAt = conversation.UpdatedAt,
            ActiveBranchId = conversation.ActiveBranchId
        });
    }

    // DELETE: api/conversations/1
    [HttpGet("{id:int}/branches")]
    public async Task<IActionResult> GetBranches(int id, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not int userId) return Unauthorized();
        var conversation = (await _unitOfWork.Repository<Conversation>()
            .FindAsync(x => x.Id == id && x.UserId == userId && x.IsActive, cancellationToken))
            .FirstOrDefault();
        if (conversation is null) return NotFound(new { message = "Conversation not found." });

        var branches = (await _unitOfWork.Repository<ConversationBranch>()
            .FindAsync(x => x.ConversationId == id, cancellationToken))
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(x => new { x.Id, x.Label, x.ParentBranchId, x.ForkedFromMessageId,
                x.CreatedAt, isActive = x.Id == conversation.ActiveBranchId })
            .ToList();
        return Ok(branches);
    }

    [HttpPut("{id:int}/branches/{branchId:int}/activate")]
    public async Task<IActionResult> ActivateBranch(int id, int branchId, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not int userId) return Unauthorized();
        var conversation = (await _unitOfWork.Repository<Conversation>()
            .FindAsync(x => x.Id == id && x.UserId == userId && x.IsActive, cancellationToken))
            .FirstOrDefault();
        if (conversation is null) return NotFound(new { message = "Conversation not found." });

        var branch = (await _unitOfWork.Repository<ConversationBranch>()
            .FindAsync(x => x.Id == branchId && x.ConversationId == id, cancellationToken))
            .FirstOrDefault();
        if (branch is null) return NotFound(new { message = "Branch not found." });

        conversation.ActiveBranchId = branch.Id;
        conversation.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Repository<Conversation>().Update(conversation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Ok(new { conversationId = id, activeBranchId = branch.Id });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        if (CurrentUserId is not int userId)
            return Unauthorized();

        var conversation = (await _unitOfWork.Repository<Conversation>()
            .FindAsync(x => x.Id == id && x.UserId == userId,
                cancellationToken)).FirstOrDefault();

        if (conversation is null)
            return NotFound("Conversation not found.");

        _unitOfWork.Repository<Conversation>().Delete(conversation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}
