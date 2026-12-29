using AIChatbot.Domain.Entities;

namespace AIChatbot.Application.Interfaces;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(User user);
}
