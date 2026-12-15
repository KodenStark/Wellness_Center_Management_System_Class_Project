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
            [typeof(StaffAvailability)] = nameof(StaffAvailability.BusinessId),
            [typeof(StaffTimeOff)] = nameof(StaffTimeOff.BusinessId),
            [typeof(ServiceResourceRequirement)] = nameof(ServiceResourceRequirement.BusinessId),
            [typeof(CancellationPolicy)] = nameof(CancellationPolicy.BusinessId),
            [typeof(Payment)] = nameof(Payment.BusinessId),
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
        public DbSet<StaffAvailability> StaffAvailabilities => Set<StaffAvailability>();
        public DbSet<StaffTimeOff> StaffTimeOffs => Set<StaffTimeOff>();
        public DbSet<ServiceResourceRequirement> ServiceResourceRequirements => Set<ServiceResourceRequirement>();
        public DbSet<CancellationPolicy> CancellationPolicies => Set<CancellationPolicy>();
        public DbSet<Payment> Payments => Set<Payment>();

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
            builder.Entity<StaffAvailability>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<StaffTimeOff>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<ServiceResourceRequirement>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<CancellationPolicy>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);
            builder.Entity<Payment>().HasQueryFilter(e => CurrentBusinessId != null && e.BusinessId == CurrentBusinessId);

            // One cancellation policy per business.
            builder.Entity<CancellationPolicy>().HasIndex(e => e.BusinessId).IsUnique();

            // A resource is listed at most once per service.
            builder.Entity<ServiceResourceRequirement>().HasIndex(e => new { e.ServiceId, e.ResourceId }).IsUnique();

            // Lookups used by the availability check.
            builder.Entity<StaffAvailability>().HasIndex(e => new { e.StaffId, e.DayOfWeek });
            builder.Entity<StaffTimeOff>().HasIndex(e => new { e.StaffId, e.StartUtc });

            // A retried charge must reuse its key, so no key may appear twice (Section 3.1.6).
            builder.Entity<Payment>().HasIndex(e => e.IdempotencyKey).IsUnique();
        }

        // Write checks (DB-01, DC-08). Records can only be saved under the current business.
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            EnforceTenantWrites();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            EnforceTenantWrites();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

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