using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wellness_Center_Management_System_Class_Project.Models;
using Wellness_Center_Management_System_Class_Project.Services;
using static Wellness_Center_Management_System_Class_Project.Models.Enums;

namespace Wellness_Center_Management_System_Class_Project.Data
{
    // Development-only. Gives three seeded clients a sign-in and adds upcoming bookings for them.
    public static class DevClientSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<AppDbContext>();
            var users = services.GetRequiredService<UserManager<UserAccount>>();
            var tenant = services.GetRequiredService<TenantContext>();

            if (await users.FindByEmailAsync("client@wms.local") is not null)
                return;

            var business = await db.Businesses.IgnoreQueryFilters().FirstOrDefaultAsync();
            if (business is null)
                return; // DevSeeder hasn't run yet.

            // Client rows are filtered by tenant, so the business has to be set before reading them.
            tenant.BusinessId = business.BusinessID;

            var maria = await db.Clients.FirstOrDefaultAsync(c => c.Email == "maria.gonzalez@example.com");
            var omar = await db.Clients.FirstOrDefaultAsync(c => c.Email == "omar.haddad@example.com");
            var grace = await db.Clients.FirstOrDefaultAsync(c => c.Email == "grace.olson@example.com");
            if (maria is null || omar is null || grace is null)
                return;

            var mariaAccount = await LinkAccountAsync(db, users, business.BusinessID, "client@wms.local", maria);
            await LinkAccountAsync(db, users, business.BusinessID, "omar.haddad@example.com", omar);
            var graceAccount = await LinkAccountAsync(db, users, business.BusinessID, "grace.olson@example.com", grace);

            var swedish = await db.Services.FirstAsync(s => s.Name == "Swedish Massage");
            var vinyasa = await db.Services.FirstAsync(s => s.Name == "Vinyasa Yoga");
            var training = await db.Services.FirstAsync(s => s.Name == "Personal Training");
            var ben = await db.StaffMembers.FirstAsync(s => s.DisplayName == "Ben Carter");
            var ava = await db.StaffMembers.FirstAsync(s => s.DisplayName == "Ava Chen");
            var priya = await db.StaffMembers.FirstAsync(s => s.DisplayName == "Priya Patel");
            var downtown = await db.Locations.FirstAsync(l => l.Name == "Downtown");
            var westside = await db.Locations.FirstAsync(l => l.Name == "Westside");

            var today = BusinessClock.TodayLocal();
            DateTime At(int days, int hour) => BusinessClock.ToUtc(today.AddDays(days).AddHours(hour));

            db.Bookings.AddRange(
                NewBooking(business.BusinessID, downtown.LocationID, maria.ClientId, swedish, ben.StaffId, At(2, 11), mariaAccount.Id),
                NewBooking(business.BusinessID, westside.LocationID, maria.ClientId, vinyasa, ava.StaffId, At(4, 9), mariaAccount.Id),
                NewBooking(business.BusinessID, downtown.LocationID, grace.ClientId, training, priya.StaffId, At(5, 17), graceAccount.Id));

            await db.SaveChangesAsync();
        }

        // Creates a sign-in for an existing client record and links the two together.
        private static async Task<UserAccount> LinkAccountAsync(AppDbContext db, UserManager<UserAccount> users,
            Guid businessId, string email, Client client)
        {
            var account = new UserAccount
            {
                UserName = email,
                Email = email,
                FirstName = client.FirstName,
                LastName = client.LastName,
                Role = UserRole.Client,
                BusinessID = businessId
            };

            var result = await users.CreateAsync(account, DevSeeder.DevPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException($"Could not create {email}: {string.Join(" ", result.Errors.Select(e => e.Description))}");

            client.AccountId = account.Id;
            await db.SaveChangesAsync();

            return account;
        }

        private static Booking NewBooking(Guid businessId, Guid locationId, Guid clientId, Service service,
            Guid providerId, DateTime start, Guid createdBy) => new()
            {
                BookingId = Guid.NewGuid(),
                BusinessId = businessId,
                LocationId = locationId,
                ClientId = clientId,
                ServiceId = service.ServiceId,
                ProviderStaffId = providerId,
                StartUtc = start,
                EndUtc = start.AddMinutes(service.DurationMinutes),
                Status = BookingStatus.Confirmed,
                Channel = BookingChannel.Online,
                CreatedByAccountId = createdBy,
                CreatedAtUtc = DateTime.UtcNow
            };
    }
}