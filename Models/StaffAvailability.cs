using System.ComponentModel.DataAnnotations.Schema;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    /// <summary>
    /// A provider's repeating weekly working hours at one location (STF-07, SCH-06).
    /// A provider is bookable only inside these hours, minus any StaffTimeOff.
    /// Times are local to the location's time zone.
    /// </summary>
    public class StaffAvailability
    {
        public Guid StaffAvailabilityId { get; set; }
        public Guid BusinessId { get; set; }
        public Business? Business { get; set; }
        public Guid StaffId { get; set; }
        [ForeignKey(nameof(StaffId))] public StaffMember? Staff { get; set; }
        public Guid LocationId { get; set; }
        public Location? Location { get; set; }

        public DayOfWeek DayOfWeek { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }

        /// <summary>First date this schedule applies. Null means it has always applied.</summary>
        public DateOnly? EffectiveFrom { get; set; }
        /// <summary>Last date this schedule applies. Null means no end date.</summary>
        public DateOnly? EffectiveTo { get; set; }
    }
}
