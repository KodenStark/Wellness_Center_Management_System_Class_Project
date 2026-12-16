using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Wellness_Center_Management_System_Class_Project.Data;
using Wellness_Center_Management_System_Class_Project.Models;

namespace Wellness_Center_Management_System_Class_Project.Services
{
    public class BusinessSettingsService
    {
        private readonly IDbContextFactory<AppDbContext> _dbFactory;
        private readonly TenantContext _tenant;

        public BusinessSettingsService(IDbContextFactory<AppDbContext> dbFactory, TenantContext tenant)
        {
            _dbFactory = dbFactory;
            _tenant = tenant;
        }

        // Each call gets its own context: the circuit-scoped AppDbContext is shared with Identity and can't run concurrent queries.
        public async Task<Business?> GetBusinessAsync()
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            return await db.Businesses.FirstOrDefaultAsync();
        }

        // Only the Owner can rename the business. The check is repeated here, not only on the page.
        public async Task RenameAsync(ClaimsPrincipal actor, string newDisplayName)
        {
            if (!actor.IsInRole(nameof(Enums.UserRole.Owner)))
                throw new UnauthorizedAccessException("Only the Owner can change the business name.");

            var name = newDisplayName.Trim();
            if (name.Length is 0 or > 100)
                throw new ArgumentException("Business name must be 1 to 100 characters.");

            if (_tenant.BusinessId is null)
                throw new InvalidOperationException("The current user's business context was not loaded. Sign out and sign in again.");

            await using var db = await _dbFactory.CreateDbContextAsync();
            var business = await db.Businesses.FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("No business is linked to this account.");
            business.DisplayName = name;

            db.AuditLogEntries.Add(new AuditLogEntry
            {
                BusinessId = business.BusinessID,
                ActorAccountId = _tenant.ActorAccountId,
                ActorEmail = _tenant.ActorEmail,
                Action = "BusinessNameChanged",
                ObjectType = nameof(Business),
                ObjectId = business.BusinessID,
                AtUtc = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
        }
    }
}