using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Wellness_Center_Management_System_Class_Project.Models;

namespace Wellness_Center_Management_System_Class_Project.Auth
{
    /// <summary>
    /// Adds the user's business ID and WMS role to the sign-in cookie, so every request
    /// knows its tenant without a database lookup, and [Authorize(Roles = "Owner")] works.
    /// The claims are written at sign-in, so a user must sign in again to pick up changes.
    /// </summary>
    public class WmsClaimsPrincipalFactory : UserClaimsPrincipalFactory<UserAccount, IdentityRole<Guid>>
    {
        public WmsClaimsPrincipalFactory(
            UserManager<UserAccount> userManager,
            RoleManager<IdentityRole<Guid>> roleManager,
            IOptions<IdentityOptions> options)
            : base(userManager, roleManager, options)
        {
        }

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(UserAccount user)
        {
            var identity = await base.GenerateClaimsAsync(user);

            identity.AddClaim(new Claim(identity.RoleClaimType, user.Role.ToString()));

            if (user.BusinessID is Guid businessId)
            {
                identity.AddClaim(new Claim(WmsClaimTypes.BusinessId, businessId.ToString()));
            }

            return identity;
        }
    }
}
