using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Wellness_Center_Management_System_Class_Project.Models;

namespace Wellness_Center_Management_System_Class_Project.Data
{
    public class AppDbContext : IdentityDbContext<UserAccount, IdentityRole<Guid>, Guid>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Business> Businesses => Set<Business>();
        public DbSet<Location> Locations => Set<Location>();
        public DbSet<Client> Clients => Set<Client>();
        public DbSet<Service> Services => Set<Service>();
        public DbSet<StaffMember> StaffMembers => Set<StaffMember>();
        public DbSet<Resource> Resources => Set<Resource>();
        public DbSet<ClassSession> ClassSessions => Set<ClassSession>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<AuditLogEntry> AuditLogEntries => Set<AuditLogEntry>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // SQL Server rejects multiple cascade-delete paths, so no relationship cascades.
            foreach (var foreignKey in builder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            AddPermissionAuditRows();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            AddPermissionAuditRows();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        // Writes an audit row for each permission-related field that changed (SEC-05, STF-05).
        private void AddPermissionAuditRows()
        {
            var rows = new List<AuditLogEntry>();

            foreach (var entry in ChangeTracker.Entries().ToList())
            {
                if (entry.State != EntityState.Modified)
                    continue;

                if (entry.Entity is UserAccount account)
                {
                    AddIfChanged(rows, entry, nameof(UserAccount.Role), "RoleChanged", account.BusinessID, account.Id);
                    AddIfChanged(rows, entry, nameof(UserAccount.Status), "StatusChanged", account.BusinessID, account.Id);
                }
                else if (entry.Entity is StaffMember staff)
                {
                    AddIfChanged(rows, entry, nameof(StaffMember.PayrollPermission), "PayrollPermissionChanged", staff.BusinessId, staff.StaffId);
                    AddIfChanged(rows, entry, nameof(StaffMember.InactiveSince), "InactiveSinceChanged", staff.BusinessId, staff.StaffId);
                }
            }

            AuditLogEntries.AddRange(rows);
        }

        private static void AddIfChanged(List<AuditLogEntry> rows, EntityEntry entry, string property, string action, Guid? businessId, Guid objectId)
        {
            if (!entry.Property(property).IsModified)
                return;

            rows.Add(new AuditLogEntry
            {
                BusinessId = businessId,
                Action = $"{action}: {Describe(entry.OriginalValues[property])} -> {Describe(entry.CurrentValues[property])}",
                ObjectType = entry.Metadata.ClrType.Name,
                ObjectId = objectId,
                AtUtc = DateTime.UtcNow
            });
        }

        private static string Describe(object? value) => value?.ToString() ?? "none";
    }
}