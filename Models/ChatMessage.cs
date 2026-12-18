using System.ComponentModel.DataAnnotations;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    // Two-way messages between a client and the business (NTF-04).
    public class ChatMessage
    {
        public Guid ChatMessageId { get; set; }
        public Guid BusinessId { get; set; }
        public Guid ClientId { get; set; }
        public Client? Client { get; set; }
        public bool FromClient { get; set; }
        public Guid? SentByAccountId { get; set; }
        [Required, MaxLength(1000)] public string Body { get; set; } = string.Empty;
        public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? ReadByBusinessAtUtc { get; set; }
    }
}