using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Wellness_Center_Management_System_Class_Project.Data;

namespace Wellness_Center_Management_System_Class_Project.Auth
{
    /// <summary>
    /// Sets TenantContext.BusinessId from the signed-in user's claim, so AppDbContext's
    /// business filters (DB-01, DC-08) work everywhere:
    ///   - TenantMiddleware covers normal HTTP requests and prerendering.
    ///   - TenantCircuitHandler covers interactive (InteractiveServer) pages, which run in
    ///     their own service scope and never see the HTTP request's TenantContext.
    /// </summary>
    public static class TenantResolution
    {
        public static IServiceCollection AddTenantResolution(this IServiceCollection services)
        {
            services.AddScoped<TenantContext>();
            services.AddScoped<CircuitHandler, TenantCircuitHandler>();
            return services;
        }

        /// <summary>Call after UseAuthentication so the user's claims are available.</summary>
        public static IApplicationBuilder UseTenantResolution(this IApplicationBuilder app) =>
            app.Use(async (context, next) =>
            {
                var tenant = context.RequestServices.GetRequiredService<TenantContext>();
                tenant.BusinessId = context.User.GetBusinessId();
                await next();
            });
    }

    public sealed class TenantCircuitHandler : CircuitHandler, IDisposable
    {
        private readonly AuthenticationStateProvider _authProvider;
        private readonly TenantContext _tenant;
        private readonly ILogger<TenantCircuitHandler> _logger;

        public TenantCircuitHandler(AuthenticationStateProvider authProvider, TenantContext tenant, ILogger<TenantCircuitHandler> logger)
        {
            _authProvider = authProvider;
            _tenant = tenant;
            _logger = logger;
        }

        // Runs before any component on the circuit renders.
        public override async Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            _authProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
            var state = await _authProvider.GetAuthenticationStateAsync();
            _tenant.BusinessId = state.User.GetBusinessId();
        }

        private async void OnAuthenticationStateChanged(Task<AuthenticationState> stateTask)
        {
            try
            {
                var state = await stateTask;
                _tenant.BusinessId = state.User.GetBusinessId();
            }
            catch (Exception ex)
            {
                // Fail closed: with no business set, the query filters return nothing.
                _tenant.BusinessId = null;
                _logger.LogError(ex, "Could not refresh the business for this circuit.");
            }
        }

        public void Dispose() => _authProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
    }
}
