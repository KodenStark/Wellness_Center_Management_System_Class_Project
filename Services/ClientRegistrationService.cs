using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wellness_Center_Management_System_Class_Project.Data;
using Wellness_Center_Management_System_Class_Project.Models;

namespace Wellness_Center_Management_System_Class_Project.Services
{
    public record ClientSignUpRequest(
        Guid BusinessId, string FirstName, string LastName, DateOnly DateOfBirth,
        string Email, string? Phone, bool SmsConsent, bool MarketingOptIn,
        string Password, string ConfirmPassword, bool AgreeTerms);

    public class ClientRegistrationService
    {
        private readonly AppDbContext _db;
        private readonly UserManager<UserAccount> _users;
        private readonly TenantContext _tenant;

        public ClientRegistrationService(AppDbContext db, UserManager<UserAccount> users, TenantContext tenant)
        {
            _db = db;
            _users = users;
            _tenant = tenant;
        }

        public async Task<UserAccount> RegisterAsync(ClientSignUpRequest r)
        {
            if (!r.AgreeTerms)
                throw new RegistrationException("Please agree to the Terms of Service and Privacy Policy.");

            if (string.IsNullOrWhiteSpace(r.FirstName) || string.IsNullOrWhiteSpace(r.LastName)
                || string.IsNullOrWhiteSpace(r.Email) || string.IsNullOrWhiteSpace(r.Password))
                throw new RegistrationException("Please fill in every required field.");

            if (r.Password != r.ConfirmPassword)
                throw new RegistrationException("The passwords don't match.");

            if (r.DateOfBirth > DateOnly.FromDateTime(DateTime.Today))
                throw new RegistrationException("Date of birth can't be in the future.");

            var centerExists = await _db.Businesses.IgnoreQueryFilters()
                .AnyAsync(b => b.BusinessID == r.BusinessId && b.SubscriptionActive);
            if (!centerExists)
                throw new RegistrationException("Choose a wellness center from the list.");

            if (await _users.FindByEmailAsync(r.Email) is not null)
                throw new RegistrationException("An account with that email already exists. Sign in instead.");

            var account = new UserAccount
            {
                UserName = r.Email,
                Email = r.Email,
                FirstName = r.FirstName.Trim(),
                LastName = r.LastName.Trim(),
                Role = Enums.UserRole.Client,
                BusinessID = r.BusinessId
            };

            var created = await _users.CreateAsync(account, r.Password);
            if (!created.Succeeded)
                throw new RegistrationException(string.Join(" ", created.Errors.Select(e => e.Description)));

            var phone = string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim();

            // Saving a client requires the tenant to be the business they're signing up with.
            _tenant.BusinessId = r.BusinessId;
            _db.Clients.Add(new Client
            {
                ClientId = Guid.NewGuid(),
                BusinessId = r.BusinessId,
                AccountId = account.Id,
                FirstName = account.FirstName,
                LastName = account.LastName,
                DateOfBirth = r.DateOfBirth,
                Email = r.Email.Trim(),
                Phone = phone,
                MarketingOptIn = r.MarketingOptIn,
                SmsConsentAtUtc = r.SmsConsent && phone is not null ? DateTime.UtcNow : null,
                IsActive = true
            });
            await _db.SaveChangesAsync();

            return account;
        }
    }
}