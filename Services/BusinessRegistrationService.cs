using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wellness_Center_Management_System_Class_Project.Data;
using Wellness_Center_Management_System_Class_Project.Models;

namespace Wellness_Center_Management_System_Class_Project.Services
{
    public record RegistrationRequest(
        string LegalName, string DisplayName, string TimeZone,
        string LocationName, string Address, string Hours,
        string FirstName, string LastName, string Email, string Password,
        Enums.UserRole Role);

    // Everything the owner sets when adding a staff account to their business.
    public record StaffAccountRequest(
        string FirstName, string LastName, string Email, string? Phone, string Password,
        Enums.UserRole Role, Enums.AccountStatus Status,
        string DisplayName, bool PayrollPermission,
        IReadOnlyCollection<Guid> LocationIds, IReadOnlyCollection<Guid> ServiceIds);

    public class RegistrationException : Exception
    {
        public RegistrationException(string message) : base(message) { }
    }

    public class BusinessRegistrationService
    {
        // Positions a person can register as. Clients don't create businesses, so Client is not listed.
        private static readonly Enums.UserRole[] AllowedRoles =
        {
            Enums.UserRole.Owner,
            Enums.UserRole.Manager,
            Enums.UserRole.RegionalManager,
            Enums.UserRole.SupportStaff,
            Enums.UserRole.ServiceProvider,
            Enums.UserRole.IndependentContractor
        };

        private readonly AppDbContext _db;
        private readonly UserManager<UserAccount> _users;
        private readonly TenantContext _tenant;

        public BusinessRegistrationService(AppDbContext db, UserManager<UserAccount> users, TenantContext tenant)
        {
            _db = db;
            _users = users;
            _tenant = tenant;
        }

        public async Task<UserAccount> RegisterAsync(RegistrationRequest r)
        {
            var required = new[] { r.LegalName, r.DisplayName, r.TimeZone, r.LocationName, r.Address, r.Hours, r.FirstName, r.LastName, r.Email, r.Password };
            if (required.Any(string.IsNullOrWhiteSpace))
                throw new RegistrationException("Please fill in every required field.");

            if (!AllowedRoles.Contains(r.Role))
                throw new RegistrationException("Choose your position from the list.");

            try
            {
                TimeZoneInfo.FindSystemTimeZoneById(r.TimeZone);
            }
            catch (TimeZoneNotFoundException)
            {
                throw new RegistrationException("That time zone isn't recognized. Use a name like America/Chicago.");
            }

            if (await _users.FindByEmailAsync(r.Email) is not null)
                throw new RegistrationException("An account with that email already exists.");

            // The account is created first, so a weak password fails before any business is saved.
            var account = new UserAccount
            {
                UserName = r.Email,
                Email = r.Email,
                FirstName = r.FirstName,
                LastName = r.LastName,
                Role = r.Role
            };

            var created = await _users.CreateAsync(account, r.Password);
            if (!created.Succeeded)
                throw new RegistrationException(string.Join(" ", created.Errors.Select(e => e.Description)));

            var business = new Business
            {
                BusinessID = Guid.NewGuid(),
                LegalName = r.LegalName,
                DisplayName = r.DisplayName,
                TimeZone = r.TimeZone,
                SubscriptionActive = true,
                HIPPAStatus = false
            };
            _db.Businesses.Add(business);
            await _db.SaveChangesAsync();

            // Saving a location requires the tenant to be this new business (DC-08).
            _tenant.BusinessId = business.BusinessID;
            _db.Locations.Add(new Location
            {
                LocationID = Guid.NewGuid(),
                BusinessID = business.BusinessID,
                Name = r.LocationName,
                Address = r.Address,
                TimeZone = r.TimeZone,
                Hours = r.Hours,
                IsActive = true
            });
            await _db.SaveChangesAsync();

            account.BusinessID = business.BusinessID;
            await _users.UpdateAsync(account);

            return account;
        }

        // Positions an owner can give a staff account. Same list as registration.
        public static IReadOnlyList<Enums.UserRole> StaffRoles => AllowedRoles;

        // Adds a staff login (UserAccount) and its staff record (StaffMember) to the current business.
        // Only the business's Owner can do this; the check is here as well as on the page.
        public async Task<UserAccount> CreateStaffAccountAsync(StaffAccountRequest r)
        {
            if (_tenant.BusinessId is not Guid businessId)
                throw new RegistrationException("Your account isn't linked to a business.");

            var actor = _tenant.ActorAccountId is Guid actorId ? await _users.FindByIdAsync(actorId.ToString()) : null;
            if (actor is null || actor.Role != Enums.UserRole.Owner || actor.BusinessID != businessId)
                throw new RegistrationException("Only the business owner can create staff accounts.");

            var required = new[] { r.FirstName, r.LastName, r.Email, r.Password, r.DisplayName };
            if (required.Any(string.IsNullOrWhiteSpace))
                throw new RegistrationException("Please fill in every required field.");

            if (!AllowedRoles.Contains(r.Role))
                throw new RegistrationException("Choose a role from the list.");

            if (r.Status == Enums.AccountStatus.Locked)
                throw new RegistrationException("A new account can be Active or Deactivated, not Locked.");

            if (await _users.FindByEmailAsync(r.Email.Trim()) is not null)
                throw new RegistrationException("An account with that email already exists.");

            // The query filters limit these to the current business, so IDs from another business are dropped
            // and caught by the count check.
            var locations = await _db.Locations.Where(l => r.LocationIds.Contains(l.LocationID)).ToListAsync();
            if (locations.Count != r.LocationIds.Count)
                throw new RegistrationException("One of the chosen locations isn't part of this business.");

            var services = await _db.Services.Where(s => r.ServiceIds.Contains(s.ServiceId)).ToListAsync();
            if (services.Count != r.ServiceIds.Count)
                throw new RegistrationException("One of the chosen services isn't part of this business.");

            // Same as registration: the login is created first, so a weak password fails before anything else is saved.
            var account = new UserAccount
            {
                UserName = r.Email.Trim(),
                Email = r.Email.Trim(),
                FirstName = r.FirstName.Trim(),
                LastName = r.LastName.Trim(),
                PhoneNumber = string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim(),
                Role = r.Role,
                Status = r.Status,
                BusinessID = businessId
            };

            var created = await _users.CreateAsync(account, r.Password);
            if (!created.Succeeded)
                throw new RegistrationException(string.Join(" ", created.Errors.Select(e => e.Description)));

            var staff = new StaffMember
            {
                StaffId = Guid.NewGuid(),
                BusinessId = businessId,
                AccountId = account.Id,
                DisplayName = r.DisplayName.Trim(),
                PayrollPermission = r.PayrollPermission,
                InactiveSince = r.Status == Enums.AccountStatus.Deactivated ? DateOnly.FromDateTime(DateTime.UtcNow) : null
            };
            staff.Locations.AddRange(locations);
            staff.Services.AddRange(services);
            _db.StaffMembers.Add(staff);

            var audit = new AuditLogEntry
            {
                AuditLogEntryId = Guid.NewGuid(),
                BusinessId = businessId,
                ActorAccountId = actor.Id,
                ActorEmail = actor.Email,
                Action = $"StaffAccountCreated: {account.Email} as {account.Role}",
                ObjectType = nameof(UserAccount),
                ObjectId = account.Id,
                AtUtc = DateTime.UtcNow
            };
            _db.AuditLogEntries.Add(audit);

            try
            {
                await _db.SaveChangesAsync();
            }
            catch
            {
                // Stop tracking the unsaved rows so they aren't retried later, and don't leave a login behind with no staff record.
                _db.Entry(staff).State = EntityState.Detached;
                _db.Entry(audit).State = EntityState.Detached;
                await _users.DeleteAsync(account);
                throw;
            }

            return account;
        }
    }
}