using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Wellness_Center_Management_System_Class_Project.Models;

namespace Wellness_Center_Management_System_Class_Project.Security
{
    public class RoleClaimsTransformation : IClaimsTransformation
    {
        private readonly UserManager<UserAccount> _users;

        public RoleClaimsTransformation(UserManager<UserAccount> users)
        {
            _users = users;
        }

        public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
        {
            if (principal.Identity?.IsAuthenticated != true)
                return principal;

            var identity = (ClaimsIdentity)principal.Identity;
            if (identity.HasClaim(c => c.Type == ClaimTypes.Role))
                return principal;

            var user = await _users.GetUserAsync(principal);
            if (user is not null)
                identity.AddClaim(new Claim(ClaimTypes.Role, user.Role.ToString()));

            return principal;
        }
    }
}