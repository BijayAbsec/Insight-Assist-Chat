using AIChatbot.Application.Interfaces;
using AIChatbot.Application.Services;
using AIChatbot.Domain.Entities;
using AIChatbot.Infrastructure.AI;
using AIChatbot.Infrastructure.Data;
using AIChatbot.Infrastructure.Repositories;
using AIChatbot.API.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AIChatbot.API.Extensions;

public static class ServiceExtensions
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Database connection string is missing.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Authentication services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        // Chat orchestration and local Ollama integration
        services.AddScoped<IChatService, ChatService>();
        services.AddHttpClient<IOllamaService, OllamaService>((serviceProvider, client) =>
        {
            var settings = serviceProvider.GetRequiredService<IConfiguration>();
            var baseUrl = settings["Ollama:BaseUrl"] ?? "http://localhost:11434/";
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var ollamaUri))
                throw new InvalidOperationException("Ollama:BaseUrl must be a valid absolute URL.");

            client.BaseAddress = new Uri(ollamaUri.ToString().TrimEnd('/') + "/");
            var timeoutSeconds = settings.GetValue<int?>("Ollama:TimeoutSeconds") ?? 180;
            client.Timeout = TimeSpan.FromSeconds(Math.Clamp(timeoutSeconds, 10, 600));
        });

        return services;
    }
}
