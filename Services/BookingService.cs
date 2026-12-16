using Microsoft.Data.SqlClient;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Wellness_Center_Management_System_Class_Project.Data;
using Wellness_Center_Management_System_Class_Project.Models;
using static Wellness_Center_Management_System_Class_Project.Models.Enums;

namespace Wellness_Center_Management_System_Class_Project.Services
{
    public class BookingConflictException : Exception
    {
        public BookingConflictException(string message) : base(message) { }
    }

    public class BookingService
    {
        private const string InMemoryProvider = "Microsoft.EntityFrameworkCore.InMemory";
        private readonly AppDbContext _db;

        public BookingService(AppDbContext db)
        {
            _db = db;
        }

        // Saves a booking only if the provider, the client (one-to-one bookings only),
        // and every requested resource are free for the whole time. (SCH-01, RES-01, DB-03)
        public async Task<Booking> CreateBookingCoreAsync(Booking booking, IEnumerable<Guid> resourceIds)
        {
            if (booking.EndUtc <= booking.StartUtc)
                throw new ArgumentException("A booking must end after it starts.");

            var ids = resourceIds.ToList();

            var resources = ids.Count == 0
                ? new List<Resource>()
                : await _db.Resources.Where(r => ids.Contains(r.ResourceId)).ToListAsync();

            if (resources.Count != ids.Count)
                throw new BookingConflictException("One or more resources could not be found for this business.");

            // SQL Server has no overlap constraint, so the checks and the insert run in one serializable transaction.
            // The in-memory test provider doesn't support transactions, so tests skip this step.
            var useTransaction = _db.Database.ProviderName != InMemoryProvider;
            using var tx = useTransaction
                ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable)
                : null;

            var sessionId = booking.ClassSessionId;
            var isClassBooking = sessionId is not null;

            // Any booking that overlaps the requested time.
            var overlapping = _db.Bookings.Where(b =>
                b.StartUtc < booking.EndUtc &&
                b.EndUtc > booking.StartUtc &&
                (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn));

            // Other students in the same class session share the instructor and room, so skip those.
            var conflicts = overlapping.Where(b =>
                sessionId == null || b.ClassSessionId == null || b.ClassSessionId != sessionId);

            if (await conflicts.AnyAsync(b => b.ProviderStaffId == booking.ProviderStaffId))
                throw new BookingConflictException("That provider is already booked at this time.");

            // Class sessions allow many clients in the same slot, so only one-to-one bookings check the client.
            if (!isClassBooking && await overlapping.AnyAsync(b => b.ClientId == booking.ClientId))
                throw new BookingConflictException("This client already has a booking at this time.");

            if (ids.Count > 0 &&
                await conflicts.AnyAsync(b => b.Resources.Any(r => ids.Contains(r.ResourceId))))
                throw new BookingConflictException("A requested room or equipment is already booked at this time.");

            booking.Resources = resources;
            _db.Bookings.Add(booking);
            await _db.SaveChangesAsync();

            if (tx is not null)
                await tx.CommitAsync();

            return booking;
        }

        // Public entry point. If SQL Server picks this request as a deadlock victim, another booking
        // won the same time slot, so report it as a conflict.
        public async Task<Booking> CreateBookingAsync(Booking booking, IEnumerable<Guid> resourceIds)
        {
            try
            {
                return await CreateBookingCoreAsync(booking, resourceIds);
            }
            catch (Exception ex) when (IsDeadlock(ex))
            {
                throw new BookingConflictException("That time was just booked by someone else. Please choose another time.");
            }
        }

        private static bool IsDeadlock(Exception ex)
        {
            for (var e = ex; e is not null; e = e.InnerException)
            {
                if (e is SqlException { Number: 1205 })
                    return true;
            }
            return false;
        }
    }
}