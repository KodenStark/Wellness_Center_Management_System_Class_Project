using System.Security.Claims;

namespace Wellness_Center_Management_System_Class_Project.Auth
{
    /// <summary>Custom claim names added to the sign-in cookie.</summary>
    public static class WmsClaimTypes
    {
        /// <summary>The signed-in user's business (tenant) ID. Missing for accounts with no business, e.g. clients.</summary>
        public const string BusinessId = "wms:business_id";
    }

    public static class ClaimsPrincipalExtensions
    {
        /// <summary>Reads the business ID claim, or null if the user is signed out or has no business.</summary>
        public static Guid? GetBusinessId(this ClaimsPrincipal user)
        {
            var value = user.FindFirstValue(WmsClaimTypes.BusinessId);
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }
}
