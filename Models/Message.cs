using System.ComponentModel.DataAnnotations;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    public enum MessageChannel { Email, Text }
    public enum MessageKind { Confirmation, Reminder }
    public enum MessageStatus { Queued, Sent, Failed }

    public class Message
    {
        public Guid MessageId { get; set; }
        public Guid BusinessId { get; set; }
        public Guid ClientId { get; set; }
        public Guid BookingId { get; set; }
        public MessageChannel Channel { get; set; }
        public MessageKind Kind { get; set; }
        public MessageStatus Status { get; set; }
        public int RetryCount { get; set; }
        [Required, MaxLength(500)] public string Body { get; set; } = string.Empty;
        [MaxLength(500)] public string? LastError { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? SentAtUtc { get; set; }
    }
}