using Microsoft.EntityFrameworkCore;
using Wellness_Center_Management_System_Class_Project.Data;
using Wellness_Center_Management_System_Class_Project.Models;

namespace Wellness_Center_Management_System_Class_Project.Services
{
    public record CancellationResult(bool IsLate, long? FeeCents);

    public class BookingCancellationService
    {
        private readonly AppDbContext _db;
        private readonly TenantContext _tenant;

        public BookingCancellationService(AppDbContext db, TenantContext tenant)
        {
            _db = db;
            _tenant = tenant;
        }

        // CXL-01 and CXL-04: cancel a booking. Cancelling inside the service's cancellation window is late.
        public async Task<CancellationResult> CancelAsync(Guid bookingId, DateTime nowUtc)
        {
            var booking = await LoadConfirmedBookingAsync(bookingId);

            if (booking.StartUtc <= nowUtc)
                throw new InvalidOperationException("A booking that has already started can't be cancelled. Record it as a no-show instead.");

            var service = await _db.Services.SingleAsync(s => s.ServiceId == booking.ServiceId);
            var deadline = booking.StartUtc.AddHours(-service.CancellationWindowHours);
            var isLate = nowUtc > deadline;

            booking.Status = Enums.BookingStatus.Cancelled;
            AddAudit(booking, isLate ? "BookingCancelledLate" : "BookingCancelled");
            await _db.SaveChangesAsync();

            return new CancellationResult(isLate, isLate ? service.NoShowFeeCents : null);
        }

        // UC-03: record that the client didn't show up. Only after the appointment's start time.
        public async Task MarkNoShowAsync(Guid bookingId, DateTime nowUtc)
        {
            var booking = await LoadConfirmedBookingAsync(bookingId);

            if (nowUtc < booking.EndUtc)
                throw new InvalidOperationException("A no-show can only be recorded after the appointment ends.");

            booking.Status = Enums.BookingStatus.NoShow;
            AddAudit(booking, "BookingNoShow");
            await _db.SaveChangesAsync();
        }

        private async Task<Booking> LoadConfirmedBookingAsync(Guid bookingId)
        {
            var booking = await _db.Bookings.SingleOrDefaultAsync(b => b.BookingId == bookingId)
                ?? throw new KeyNotFoundException("Booking not found.");

            if (booking.Status != Enums.BookingStatus.Confirmed)
                throw new InvalidOperationException($"This booking is {booking.Status} and can't be changed.");

            return booking;
        }

        private void AddAudit(Booking booking, string action)
        {
            _db.AuditLogEntries.Add(new AuditLogEntry
            {
                BusinessId = booking.BusinessId,
                ActorAccountId = _tenant.ActorAccountId,
                ActorEmail = _tenant.ActorEmail,
                Action = action,
                ObjectType = nameof(Booking),
                ObjectId = booking.BookingId,
                AtUtc = DateTime.UtcNow
            });
        }
    }
}