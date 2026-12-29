using AIChatbot.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AIChatbot.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SystemController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        public SystemController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("status")]
        public async Task<IActionResult> GetStatus(
            CancellationToken cancellationToken)
        {
            var databaseConnected =
                await _context.Database.CanConnectAsync(cancellationToken);

            return Ok(new
            {
                Application = "AI Chatbot API",
                Status = "Running",
                Database = databaseConnected
                    ? "Connected"
                    : "Disconnected",
                Environment = Environment.GetEnvironmentVariable(
                    "ASPNETCORE_ENVIRONMENT")
            });
        }
    }
}
