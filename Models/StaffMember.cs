using System.ComponentModel.DataAnnotations;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    public class StaffMember
    {
        [Key] public Guid StaffId { get; set; }
        public Guid BusinessId { get; set; }
        public Business? Business { get; set; }
        public Guid AccountId { get; set; }
        public UserAccount? Account { get; set; }
        [Required, MaxLength(100)] public string DisplayName { get; set; } = string.Empty;
        public bool PayrollPermission { get; set; } 
        public DateOnly? InactiveSince { get; set; }
        public List<Location> Locations { get; set; } = new();  
        public List<Service> Services { get; set; } = new();
        public List<StaffAvailability> Availability { get; set; } = new();
        public List<StaffTimeOff> TimeOff { get; set; } = new();
    }
}
