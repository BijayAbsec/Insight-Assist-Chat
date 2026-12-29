using System;
using System.Collections.Generic;
using System.Text;

namespace AIChatbot.Domain.Entities
{
    public class Conversation
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public string Title { get; set; } = "New Conversation";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public bool IsActive { get; set; } = true;

        public int? ActiveBranchId { get; set; }

        // Navigation properties
        public User User { get; set; } = null!;

        public ICollection<ConversationBranch> Branches { get; set; } = new List<ConversationBranch>();

        public ICollection<Message> Messages { get; set; }
            = new List<Message>();
    }
}
