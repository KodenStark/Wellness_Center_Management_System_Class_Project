using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    public class ClassSession
    {
        public Guid ClassSessionId { get; set; }
        public Guid BusinessId { get; set; }
        public Business? Business { get; set; }
        public Guid LocationId { get; set; }
        public Location? Location { get; set; }
        public Guid ServiceId { get; set; }
        public Service? Service { get; set; }
        public Guid InstructorStaffId { get; set; }
        [ForeignKey(nameof(InstructorStaffId))] public StaffMember? Instructor { get; set; }
        public DateTime StartUtc { get; set; }
        public DateTime EndUtc { get; set; }
        [Range(1, 500)] public int Capacity { get; set; }
        public bool IsVirtual { get; set; }
        public List<Booking> Roster { get; set; } = new();
    }
}
