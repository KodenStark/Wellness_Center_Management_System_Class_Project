using System.ComponentModel.DataAnnotations;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    public class Client
    {
        public Guid ClientId { get; set; }
        public Guid BusinessId { get; set; }
        public Business? Business { get; set; }
        public Guid? AccountId { get; set; }           
        public UserAccount? Account { get; set; }
        [Required, MaxLength(100)] public string FirstName { get; set; } = string.Empty;
        [Required, MaxLength(100)] public string LastName { get; set; } = string.Empty;
        [MaxLength(256), EmailAddress] public string? Email { get; set; }
        [MaxLength(20), Phone] public string? Phone { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public bool MarketingOptIn { get; set; } = false;  
        public DateTime? SmsConsentAtUtc { get; set; }
        public DateTime? EmailOptOutAtUtc { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
