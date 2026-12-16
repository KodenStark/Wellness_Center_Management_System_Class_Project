using Microsoft.AspNetCore.Identity;
using Wellness_Center_Management_System_Class_Project.Data;
using Wellness_Center_Management_System_Class_Project.Models;

namespace Wellness_Center_Management_System_Class_Project.Services
{
    public record RegistrationRequest(
        string LegalName, string DisplayName, string TimeZone,
        string LocationName, string Address, string Hours,
        string FirstName, string LastName, string Email, string Password);

    public class RegistrationException : Exception
    {
        public RegistrationException(string message) : base(message) { }
    }

    public class BusinessRegistrationService
    {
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

            // The owner is created first, so a weak password fails before any business is saved.
            var owner = new UserAccount
            {
                UserName = r.Email,
                Email = r.Email,
                FirstName = r.FirstName,
                LastName = r.LastName,
                Role = Enums.UserRole.Owner
            };

            var created = await _users.CreateAsync(owner, r.Password);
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

            owner.BusinessID = business.BusinessID;
            await _users.UpdateAsync(owner);

            return owner;
        }
    }
}