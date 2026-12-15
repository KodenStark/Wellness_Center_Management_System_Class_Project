using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    /// <summary>
    /// A one-off block when a provider is not bookable (vacation, sick day, meeting).
    /// Overrides StaffAvailability for that period.
    /// </summary>
    public class StaffTimeOff
    {
        public Guid StaffTimeOffId { get; set; }
        public Guid BusinessId { get; set; }
        public Business? Business { get; set; }
        public Guid StaffId { get; set; }
        [ForeignKey(nameof(StaffId))] public StaffMember? Staff { get; set; }

        public DateTime StartUtc { get; set; }
        public DateTime EndUtc { get; set; }
        [MaxLength(200)] public string? Reason { get; set; }
    }
}
