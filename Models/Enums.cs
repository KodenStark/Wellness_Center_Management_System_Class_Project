namespace Wellness_Center_Management_System_Class_Project.Models
{
    public class Enums
    {
        public enum UserRole { Owner, Manager, RegionalManager, SupportStaff, ServiceProvider, IndependentContractor, Client }
        public enum AccountStatus { Active, Locked, Deactivated }
        public enum ResourceType { Room, Equipment }
        public enum BookingStatus { Confirmed, CheckedIn, Completed, Cancelled, NoShow }
        public enum BookingChannel { Online, InPerson }
    }
}
