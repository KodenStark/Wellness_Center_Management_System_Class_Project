using System.ComponentModel.DataAnnotations;
using static Wellness_Center_Management_System_Class_Project.Models.Enums;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    public class Resource
    {
        public Guid ResourceId { get; set; }
        public Guid BusinessId { get; set; }
        public Business? Business { get; set; }
        public Guid LocationId { get; set; }
        public Location? Location { get; set; }
        [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;
        public ResourceType Type { get; set; }
        public bool IsActive { get; set; } = true;
        public List<Booking> Bookings { get; set; } = new();
    }
}
