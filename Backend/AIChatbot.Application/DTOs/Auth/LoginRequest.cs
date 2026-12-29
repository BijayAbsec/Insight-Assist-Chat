using System.ComponentModel.DataAnnotations;

namespace AIChatbot.Application.DTOs.Auth;

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
