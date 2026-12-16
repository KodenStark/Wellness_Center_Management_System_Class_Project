using System.ComponentModel.DataAnnotations;
using System.Reflection.Metadata;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    public class Location
    {
        [Key] public Guid LocationID { get; set; }
        public Guid BusinessID { get; set; }
        public Business? Business { get; set; }
        [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;
        [Required, MaxLength(300)] public string Address { get; set; } = string.Empty;
        [Required, MaxLength(50)] public string TimeZone {  get; set; } = "America/Chicago";
        [MaxLength(500)] public string Hours { get; set; }
        public bool IsActive { get; set; }
        public List<StaffMember> Staff { get; set; } = new();
        public List<Resource> Resources { get; set; } = new();
    }
}
