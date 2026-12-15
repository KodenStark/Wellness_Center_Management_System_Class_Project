namespace Wellness_Center_Management_System_Class_Project.Models
{
    public class Enums
    {
        public enum UserRole { Owner, Manager, RegionalManager, SupportStaff, ServiceProvider, IndependentContractor, Client }
        public enum AccountStatus { Active, Locked, Deactivated }
        public enum ResourceType { Room, Equipment }
        public enum BookingStatus { Confirmed, CheckedIn, Completed, Cancelled, NoShow }
        public enum BookingChannel { Online, InPerson }
        public enum PaymentMethod { Card, DigitalWallet, Cash }
        public enum PaymentStatus { Pending, Paid, Declined, Failed, Refunded, Disputed }
        public enum PaymentPurpose { Deposit, ServicePayment, NoShowFee, Membership, Retail, Other }
    }
}
