using System.ComponentModel.DataAnnotations;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    public class AuditLogEntry
    {
         public Guid AuditLogEntryId { get; set; }
        public Guid? BusinessId { get; set; }
        public Guid? ActorAccountId { get; set; }
        [MaxLength(256)] public string? ActorEmail { get; set; }
        [Required, MaxLength(100)] public string Action { get; set; } = string.Empty;
        [Required, MaxLength(100)] public string ObjectType { get; set; } = string.Empty;
        public Guid? ObjectId { get; set; }
        public DateTime AtUtc { get; set; } = DateTime.UtcNow;
    }
}