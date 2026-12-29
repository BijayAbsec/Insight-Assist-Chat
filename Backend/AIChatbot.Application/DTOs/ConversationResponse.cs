using System;
using System.Collections.Generic;
using System.Text;

namespace AIChatbot.Application.DTOs
{
    public class ConversationResponse
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public string Title { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public int? ActiveBranchId { get; set; }
    }
}
