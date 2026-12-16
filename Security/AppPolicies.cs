using Wellness_Center_Management_System_Class_Project.Models;
using Wellness_Center_Management_System_Class_Project.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Wellness_Center_Management_System_Class_Project.Security
{
    // Use these names instead of typing policy strings, so a typo fails at build time.
    public static class AppPolicies
    {
        public const string OwnerOnly = "OwnerOnly";             // permissions, subscription, audit log
        public const string ManagerLevel = "ManagerLevel";       // schedules, staff, reports, inventory
        public const string FrontDeskLevel = "FrontDeskLevel";   // booking, check-in, point of sale
        public const string BusinessStaff = "BusinessStaff";     // any business-side account, including providers
    }
}
public static class AppPolicyRegistration
{
    public static IServiceCollection AddWmsPolicies(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(AppPolicies.OwnerOnly, p => p.RequireRole(
                nameof(Enums.UserRole.Owner)))
            .AddPolicy(AppPolicies.ManagerLevel, p => p.RequireRole(
                nameof(Enums.UserRole.Owner),
                nameof(Enums.UserRole.Manager),
                nameof(Enums.UserRole.RegionalManager)))
            .AddPolicy(AppPolicies.FrontDeskLevel, p => p.RequireRole(
                nameof(Enums.UserRole.Owner),
                nameof(Enums.UserRole.Manager),
                nameof(Enums.UserRole.RegionalManager),
                nameof(Enums.UserRole.SupportStaff)))
            .AddPolicy(AppPolicies.BusinessStaff, p => p.RequireRole(
                nameof(Enums.UserRole.Owner),
                nameof(Enums.UserRole.Manager),
                nameof(Enums.UserRole.RegionalManager),
                nameof(Enums.UserRole.SupportStaff),
                nameof(Enums.UserRole.ServiceProvider),
                nameof(Enums.UserRole.IndependentContractor)));

        return services;
    }
}