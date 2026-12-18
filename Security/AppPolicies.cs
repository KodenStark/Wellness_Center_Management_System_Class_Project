using Wellness_Center_Management_System_Class_Project.Models;
using Wellness_Center_Management_System_Class_Project.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Wellness_Center_Management_System_Class_Project.Security
{
   
    public static class AppPolicies
    {
        public const string OwnerOnly = "OwnerOnly";             
        public const string ManagerLevel = "ManagerLevel";       
        public const string FrontDeskLevel = "FrontDeskLevel";   
        public const string BusinessStaff = "BusinessStaff";     
        public const string ViewBookings = "ViewBookings";
        public const string ViewScheduling = "ViewScheduling";
        public const string ViewCancellations = "ViewCancellations";
        public const string ViewClientRecords = "ViewClientRecords";
        public const string ViewClientEngagement = "ViewClientEngagement";
        public const string ViewStaffing = "ViewStaffing";
        public const string ViewInventory = "ViewInventory";
        public const string ViewPayments = "ViewPayments";
        public const string ViewSecurity = "ViewSecurity";
        public const string ViewMySchedule = "ViewMySchedule";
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

        
        string[] frontDesk =
        {
            nameof(Enums.UserRole.Owner),
            nameof(Enums.UserRole.Manager),
            nameof(Enums.UserRole.RegionalManager),
            nameof(Enums.UserRole.SupportStaff)
        };
        string[] managers =
        {
            nameof(Enums.UserRole.Owner),
            nameof(Enums.UserRole.Manager),
            nameof(Enums.UserRole.RegionalManager)
        };

        services.AddAuthorizationBuilder()
            .AddPolicy(AppPolicies.ViewBookings, p => p.RequireRole(frontDesk))
            .AddPolicy(AppPolicies.ViewScheduling, p => p.RequireRole(frontDesk))
            .AddPolicy(AppPolicies.ViewCancellations, p => p.RequireRole(frontDesk))
            .AddPolicy(AppPolicies.ViewClientRecords, p => p.RequireRole(frontDesk))
            .AddPolicy(AppPolicies.ViewClientEngagement, p => p.RequireRole(frontDesk))
            .AddPolicy(AppPolicies.ViewStaffing, p => p.RequireRole(managers))
            .AddPolicy(AppPolicies.ViewInventory, p => p.RequireRole(managers))
            .AddPolicy(AppPolicies.ViewPayments, p => p.RequireRole(managers))
            .AddPolicy(AppPolicies.ViewSecurity, p => p.RequireRole(managers))
            .AddPolicy(AppPolicies.ViewMySchedule, p => p.RequireRole(nameof(Enums.UserRole.ServiceProvider)));

        return services;
    }
}