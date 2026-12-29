using System;
using System.Collections.Generic;
using System.Text;

namespace AIChatbot.Application.DTOs
{
    public class MessageResponse
    {
        public int Id { get; set; }

        public int ConversationId { get; set; }

        public int BranchId { get; set; }

        public string Role { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}
