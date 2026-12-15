using System.ComponentModel.DataAnnotations.Schema;
using static Wellness_Center_Management_System_Class_Project.Models.Enums;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    public class Booking
    {
        public Guid BookingId { get; set; }
        public Guid BusinessId { get; set; }
        public Business? Business { get; set; }
        public Guid LocationId { get; set; }
        public Location? Location { get; set; }
        public Guid ClientId { get; set; }
        public Client? Client { get; set; }
        public Guid ServiceId { get; set; }
        public Service? Service { get; set; }
        public Guid ProviderStaffId { get; set; }
        [ForeignKey(nameof(ProviderStaffId))] public StaffMember? Provider { get; set; }
        public Guid? ClassSessionId { get; set; }
        public ClassSession? ClassSession { get; set; }
        public DateTime StartUtc { get; set; }
        public DateTime EndUtc { get; set; }
        public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
        public BookingChannel Channel { get; set; }
        public long? DepositCents { get; set; }
        public Guid CreatedByAccountId { get; set; }
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public List<Resource> Resources { get; set; } = new();
    }
}
