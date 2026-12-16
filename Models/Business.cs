using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    public class Business
    {
        public Guid BusinessID { get; set; }

        [Required, MaxLength(200)] public string LegalName { get; set; } = string.Empty;
        [Required, MaxLength(100)] public string DisplayName { get; set; } = string.Empty;
        [Required, MaxLength(50)] public string TimeZone { get; set; } = "America/Chicago";
        public bool SubscriptionActive { get; set; } = true;
        public DateTime? SubscriptionEndDate { get; set; }
        public bool HIPPAStatus { get; set; }

        public List<Location> Locations { get; set; } = new();
        public int ReminderLeadHours { get; set; } = 24;
    }
}
