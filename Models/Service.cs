using System.ComponentModel.DataAnnotations;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    public class Service
    {
        public Guid ServiceId { get; set; }
        public Guid BusinessId { get; set; }
        public Business? Business { get; set; }
        [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;
        [MaxLength(1000)] public string? Description { get; set; }   // shown on public listings
        [Range(1, 1440)] public int DurationMinutes { get; set; }
        public long PriceCents { get; set; }
        public int CancellationWindowHours { get; set; } = 24;
        public long? NoShowFeeCents { get; set; }
        public bool RequiresIntakeForm { get; set; }
        public bool IsActive { get; set; } = true;
        public List<StaffMember> EligibleProviders { get; set; } = new();
        public List<ServiceResourceRequirement> ResourceRequirements { get; set; } = new();
    }
}
