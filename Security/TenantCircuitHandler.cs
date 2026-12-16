using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Identity;
using Wellness_Center_Management_System_Class_Project.Data;
using Wellness_Center_Management_System_Class_Project.Models;

namespace Wellness_Center_Management_System_Class_Project.Security
{
    // Fills the circuit's TenantContext before any component renders, so pages and services
    // never see an empty tenant regardless of component initialization order.
    public class TenantCircuitHandler : CircuitHandler
    {
        private readonly AuthenticationStateProvider _auth;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly TenantContext _tenant;

        public TenantCircuitHandler(
            AuthenticationStateProvider auth,
            IServiceScopeFactory scopeFactory,
            TenantContext tenant)
        {
            _auth = auth;
            _scopeFactory = scopeFactory;
            _tenant = tenant;
        }

        public override async Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            var state = await _auth.GetAuthenticationStateAsync();
            await TenantLoader.LoadAsync(_scopeFactory, state.User, _tenant);
        }
    }

    public static class TenantLoader
    {
        public static async Task LoadAsync(IServiceScopeFactory scopeFactory, ClaimsPrincipal principal, TenantContext tenant)
        {
            if (principal.Identity?.IsAuthenticated != true)
                return;

            // Own scope = own DbContext/connection, so this lookup can't overlap with other queries on the caller's context.
            using var scope = scopeFactory.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<UserAccount>>();
            var user = await users.GetUserAsync(principal);

            tenant.BusinessId = user?.BusinessID;
            tenant.ActorAccountId = user?.Id;
            tenant.ActorEmail = user?.Email;
        }
    }
}
