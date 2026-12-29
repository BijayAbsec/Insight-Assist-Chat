using AIChatbot.Application.DTOs.Auth;
using AIChatbot.Application.Interfaces;
using AIChatbot.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace AIChatbot.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthService(
        IUnitOfWork unitOfWork,
        IPasswordHasher<User> passwordHasher,
        IJwtTokenService jwtTokenService)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var fullName = request.FullName?.Trim() ?? string.Empty;
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ArgumentException("Full name, email, and password are required.");
        }

        if (request.Password.Length < 8)
            throw new ArgumentException("Password must contain at least 8 characters.");

        var existingUsers = await _unitOfWork.Repository<User>()
            .FindAsync(x => x.Email == email, cancellationToken);

        if (existingUsers.Any())
            throw new InvalidOperationException("An account with this email already exists.");

        var user = new User
        {
            FullName = fullName,
            Email = email,
            // Public registration must never allow callers to choose privileged roles.
            Role = "Customer",
            IsActive = true
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        await _unitOfWork.Repository<User>().AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CreateAuthResponse(user);
    }

    public async Task<AuthResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var users = await _unitOfWork.Repository<User>()
            .FindAsync(x => x.Email == email, cancellationToken);

        var user = users.FirstOrDefault();

        // Use the same response for unknown email and incorrect password.
        if (user is null || !user.IsActive)
            return null;

        var verification = _passwordHasher.VerifyHashedPassword(
            user, user.PasswordHash, request.Password);

        if (verification == PasswordVerificationResult.Failed)
            return null;

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            _unitOfWork.Repository<User>().Update(user);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return CreateAuthResponse(user);
    }

    private AuthResponse CreateAuthResponse(User user)
    {
        var jwt = _jwtTokenService.GenerateToken(user);

        return new AuthResponse
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            AccessToken = jwt.Token,
            ExpiresAtUtc = jwt.ExpiresAtUtc
        };
    }
}
