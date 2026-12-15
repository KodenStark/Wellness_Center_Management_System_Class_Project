using System.ComponentModel.DataAnnotations;
using static Wellness_Center_Management_System_Class_Project.Models.Enums;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    public class UserAccount
    {
        [Key] public Guid AccountID { get; set; }
        public Guid? BusinessID { get; set; }
        public Business? Business { get; set; }
        [Required, MaxLength(256), EmailAddress] public string EmailAddress { get; set; } = string.Empty;
        [Required] public string PasswordHash { get; set; } = string.Empty;
        public UserRole Role { get; set; }

        public AccountStatus Status { get; set; } = AccountStatus.Active;
        public bool MFAEnabled { get; set; }
        public int FailedLoginCount { get; set; }
        public DateTime? LockedUntil { get; set; }
        public DateTime? LastSignIn {  get; set; }
        public Guid GuardianAccountID { get; set; }
        public UserAccount? Guardian {  get; set; }

    }
}
