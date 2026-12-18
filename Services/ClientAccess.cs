using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Wellness_Center_Management_System_Class_Project.Data;
using Wellness_Center_Management_System_Class_Project.Models;

namespace Wellness_Center_Management_System_Class_Project.Services
{
    public class ClientAccess
    {
        private readonly AppDbContext _db;

        public ClientAccess(AppDbContext db)
        {
            _db = db;
        }

        // Finds the Client record that belongs to the signed-in account.
        public async Task<Client?> GetCurrentClientAsync(ClaimsPrincipal user)
        {
            var claim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(claim, out var accountId))
                return null;

            return await _db.Clients.FirstOrDefaultAsync(c => c.AccountId == accountId);
        }

        // Clients under 18 can't book until a parent or guardian has linked their account to theirs.
        public async Task<string?> BookingBlockReasonAsync(Client client)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            if (client.DateOfBirth.AddYears(18) <= today)
                return null;

            if (client.AccountId is null)
                return "This account can't book yet. Please contact the front desk.";

            var hasGuardian = await _db.Users.AnyAsync(u => u.Id == client.AccountId && u.GuardianAccountID != null);
            return hasGuardian
                ? null
                : "Clients under 18 need a parent or guardian linked to their account before booking. Ask your guardian to link it under My family.";
        }
    }
}