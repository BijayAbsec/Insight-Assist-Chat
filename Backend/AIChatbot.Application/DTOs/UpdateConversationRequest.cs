using System.ComponentModel.DataAnnotations;

namespace AIChatbot.Application.DTOs;

public sealed class UpdateConversationRequest
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;
}
