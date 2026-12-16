using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using static Wellness_Center_Management_System_Class_Project.Models.Enums;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    public class UserAccount : IdentityUser<Guid>
    {
        public Guid? BusinessID { get; set; }
        public Business? Business { get; set; }
        public UserRole Role { get; set; }
        public AccountStatus Status { get; set; } = AccountStatus.Active;
        public DateTime? LastSignIn { get; set; }
        public Guid? GuardianAccountID { get; set; }
        public UserAccount? Guardian { get; set; }
        [MaxLength(100)] public string FirstName { get; set; } = string.Empty;
        [MaxLength(100)] public string LastName { get; set; } = string.Empty;
    }
}