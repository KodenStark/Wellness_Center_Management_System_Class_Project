using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Wellness_Center_Management_System_Class_Project.Models;

namespace Wellness_Center_Management_System_Class_Project.Data
{
    public class AppDbContext : IdentityDbContext<UserAccount, IdentityRole<Guid>, Guid>
    {
        private readonly TenantContext _tenant;

        public AppDbContext(DbContextOptions<AppDbContext> options, TenantContext tenant) : base(options)
        {
            _tenant = tenant;
        }

        private Guid? CurrentBusinessId => _tenant.BusinessId;

        // The business-ID property on each tenant-owned table. Business and AuditLogEntry are handled separately.
        private static readonly Dictionary<Type, string> TenantProperty = new()
        {
            [typeof(Location)] = nameof(Location.BusinessID),
            [typeof(Client)] = nameof(Client.BusinessId),
            [typeof(Service)] = nameof(Service.BusinessId),
            [typeof(StaffMember)] = nameof(StaffMember.BusinessId),
            [typeof(Resource)] = nameof(Resource.BusinessId),
            [typeof(ClassSession)] = nameof(ClassSession.BusinessId),
            [typeof(Booking)] = nameof(Booking.BusinessId),
            [typeof(CheckIn)] = nameof(CheckIn.BusinessId),
            [typeof(Message)] = nameof(Message.BusinessId),
            [typeof(InventoryItem)] = nameof(InventoryItem.BusinessId),
            [typeof(ChatMessage)] = nameof(ChatMessage.BusinessId),
        };

        public DbSet<Business> Businesses => Set<Business>();
        public DbSet<Location> Locations => Set<Location>();
        public DbSet<Client> Clients => Set<Client>();
        public DbSet<Service> Services => Set<Service>();
        public DbSet<StaffMember> StaffMembers => Set<StaffMember>();
        public DbSet<Resource> Resources => Set<Resource>();
        public DbSet<ClassSession> ClassSessions => Set<ClassSession>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<AuditLogEntry> AuditLogEntries => Set<AuditLogEntry>();
        public DbSet<CheckIn> CheckIns => Set<CheckIn>();
        public DbSet<Message> Messages => Set<Message>();
        public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
        public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // SQL Server rejects multiple cascade-delete paths, so no relationship cascades.
            foreach (var foreignKey in builder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;

            // Read filters (DB-01, DC-08, SEC-01). If no business is set, nothing matches.
            builder.Entity<Business>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessID == CurrentBusinessId);
            builder.Entity<Location>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessID == CurrentBusinessId);
            builder.Entity<Client>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<Service>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<StaffMember>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<Resource>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<ClassSession>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<Booking>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<AuditLogEntry>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<CheckIn>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<Message>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<InventoryItem>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<ChatMessage>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);

            // CHK-05: one check-in per booking.
            builder.Entity<CheckIn>().HasIndex(c => c.BookingId).IsUnique();
        }

        // Write checks (DB-01, DC-08). Records can only be saved under the current business.
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            AddPermissionAuditRows();
            EnforceTenantWrites();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            AddPermissionAuditRows();
            EnforceTenantWrites();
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

        private void AddIfChanged(List<AuditLogEntry> rows, EntityEntry entry, string property, string action, Guid? businessId, Guid objectId)
        {
            if (!entry.Property(property).IsModified)
                return;

            rows.Add(new AuditLogEntry
            {
                BusinessId = businessId,
                ActorAccountId = _tenant.ActorAccountId,
                ActorEmail = _tenant.ActorEmail,
                Action = $"{action}: {Describe(entry.OriginalValues[property])} -> {Describe(entry.CurrentValues[property])}",
                ObjectType = entry.Metadata.ClrType.Name,
                ObjectId = objectId,
                AtUtc = DateTime.UtcNow
            });
        }

        private static string Describe(object? value) => value?.ToString() ?? "none";

        private void EnforceTenantWrites()
        {
            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.State is not (EntityState.Added or EntityState.Modified))
                    continue;

                if (entry.Entity is Business business)
                {
                    // New businesses are created during registration, before anyone is signed in.
                    // Existing businesses can only be changed by their own business.
                    if (entry.State == EntityState.Modified && business.BusinessID != CurrentBusinessId)
                        throw Blocked(nameof(Business));
                    continue;
                }

                if (entry.Entity is AuditLogEntry)
                    continue; // Failed sign-ins are logged before any business is known.

                if (!TenantProperty.TryGetValue(entry.Entity.GetType(), out var propertyName))
                    continue;

                var owner = entry.Property(propertyName).CurrentValue as Guid?;
                if (CurrentBusinessId is null || owner != CurrentBusinessId)
                    throw Blocked(entry.Entity.GetType().Name);
            }
        }

        private static InvalidOperationException Blocked(string entityName) =>
            new($"Blocked a save to {entityName} outside the current business.");
    }
}