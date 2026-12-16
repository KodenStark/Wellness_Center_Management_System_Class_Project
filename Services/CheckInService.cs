using Microsoft.EntityFrameworkCore;
using Wellness_Center_Management_System_Class_Project.Data;
using Wellness_Center_Management_System_Class_Project.Models;

namespace Wellness_Center_Management_System_Class_Project.Services
{
    public class CheckInService
    {
        private static readonly TimeSpan SelfServiceOpensBefore = TimeSpan.FromMinutes(30); // CHK-02

        private readonly AppDbContext _db;
        private readonly TenantContext _tenant;

        public CheckInService(AppDbContext db, TenantContext tenant)
        {
            _db = db;
            _tenant = tenant;
        }

        public async Task<CheckIn> CheckInAsync(Guid bookingId, CheckInSource source, Guid actorAccountId, DateTime nowUtc, bool confirmNoShow = false)
        {
            var booking = await _db.Bookings.SingleOrDefaultAsync(b => b.BookingId == bookingId)
                ?? throw new KeyNotFoundException("Booking not found.");

            // CHK-05: a repeat check-in is ignored and logged.
            var existing = await _db.CheckIns.SingleOrDefaultAsync(c => c.BookingId == bookingId);
            if (existing is not null)
            {
                AddAudit(booking, "CheckInRepeatIgnored", actorAccountId);
                await _db.SaveChangesAsync();
                return existing;
            }

            switch (booking.Status)
            {
                case Enums.BookingStatus.Confirmed:
                    if (nowUtc >= booking.EndUtc)
                        throw new InvalidOperationException("This appointment has already ended.");
                    break;
                case Enums.BookingStatus.NoShow when confirmNoShow:
                    AddAudit(booking, "NoShowOverridden", actorAccountId); // UC-02: status changes only after confirmation
                    break;
                case Enums.BookingStatus.NoShow:
                    throw new InvalidOperationException("This client was marked a no-show. Confirm before checking them in.");
                default:
                    throw new InvalidOperationException($"This booking is {booking.Status} and can't be checked in.");
            }

            if (source == CheckInSource.SelfService)
            {
                var opensAt = booking.StartUtc - SelfServiceOpensBefore;
                if (nowUtc < opensAt)
                    throw new InvalidOperationException($"Self-service check-in opens at {opensAt:HH:mm} UTC.");
            }
            else if (nowUtc.Date != booking.StartUtc.Date) // CHK-01: same day
            {
                throw new InvalidOperationException("Front Desk check-in is only allowed on the day of the appointment.");
            }

            var checkIn = new CheckIn
            {
                CheckInId = Guid.NewGuid(),
                BusinessId = booking.BusinessId,
                BookingId = booking.BookingId,
                CheckedInAtUtc = nowUtc,           // CHK-03
                CheckedInByAccountId = actorAccountId, // CHK-03
                Source = source
            };

            booking.Status = Enums.BookingStatus.CheckedIn;
            _db.CheckIns.Add(checkIn);
            AddAudit(booking, "CheckedIn", actorAccountId);
            await _db.SaveChangesAsync();

            return checkIn;
        }

        private void AddAudit(Booking booking, string action, Guid actorAccountId)
        {
            _db.AuditLogEntries.Add(new AuditLogEntry
            {
                BusinessId = booking.BusinessId,
                ActorAccountId = actorAccountId,
                ActorEmail = _tenant.ActorEmail,
                Action = action,
                ObjectType = nameof(Booking),
                ObjectId = booking.BookingId,
                AtUtc = DateTime.UtcNow
            });
        }
    }
}