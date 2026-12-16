namespace Wellness_Center_Management_System_Class_Project.Models
{
    public enum CheckInSource { FrontDesk, SelfService }

    public class CheckIn
    {
        public Guid CheckInId { get; set; }
        public Guid BusinessId { get; set; }
        public Guid BookingId { get; set; }
        public Booking? Booking { get; set; }
        public DateTime CheckedInAtUtc { get; set; }
        public Guid CheckedInByAccountId { get; set; }
        public CheckInSource Source { get; set; }
    }
}