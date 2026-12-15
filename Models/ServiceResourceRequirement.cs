namespace Wellness_Center_Management_System_Class_Project.Models
{
    /// <summary>
    /// A room or piece of equipment that a service needs (SCH-01, RES-02).
    /// When booking at a location, every required resource at that location must be free,
    /// or the booking is rejected and nothing is saved.
    /// </summary>
    public class ServiceResourceRequirement
    {
        public Guid ServiceResourceRequirementId { get; set; }
        public Guid BusinessId { get; set; }
        public Business? Business { get; set; }
        public Guid ServiceId { get; set; }
        public Service? Service { get; set; }
        public Guid ResourceId { get; set; }
        public Resource? Resource { get; set; }
    }
}
