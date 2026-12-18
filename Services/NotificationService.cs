using Microsoft.EntityFrameworkCore;
using Wellness_Center_Management_System_Class_Project.Data;
using Wellness_Center_Management_System_Class_Project.Models;

namespace Wellness_Center_Management_System_Class_Project.Services
{
    public record EmailAttachment(string FileName, byte[] Content, string ContentType);

    public interface IMessageSender
    {
        Task SendEmailAsync(string to, string subject, string body, EmailAttachment? attachment);
        Task SendTextAsync(string to, string body);
    }

    // Placeholder until the email and SMS providers are chosen (SW-02, SW-03).
    public class ConsoleMessageSender : IMessageSender
    {
        public Task SendEmailAsync(string to, string subject, string body, EmailAttachment? attachment)
        {
            var note = attachment is null ? string.Empty : $" [attached: {attachment.FileName}]";
            Console.WriteLine($"[email to {to}] {subject}: {body}{note}");
            return Task.CompletedTask;
        }

        public Task SendTextAsync(string to, string body)
        {
            Console.WriteLine($"[text to {to}] {body}");
            return Task.CompletedTask;
        }
    }

    public class NotificationService
    {
        private const int MaxRetries = 3; // NTF-03

        private readonly AppDbContext _db;
        private readonly IMessageSender _sender;

        public NotificationService(AppDbContext db, IMessageSender sender)
        {
            _db = db;
            _sender = sender;
        }

        // NTF-01: booking confirmation (COM-02). Emails include a PDF receipt.
        public Task<Message?> SendConfirmationAsync(Booking booking) =>
            QueueAndSendAsync(booking, MessageKind.Confirmation, "Your appointment is confirmed for {0}.");

        // NTF-02: reminders at the business's interval (COM-03). Each booking gets one reminder.
        public async Task<int> SendDueRemindersAsync(DateTime nowUtc)
        {
            var business = await _db.Businesses.SingleAsync();
            var until = nowUtc + TimeSpan.FromHours(business.ReminderLeadHours);

            var due = await _db.Bookings
                .Where(b => b.Status == Enums.BookingStatus.Confirmed && b.StartUtc > nowUtc && b.StartUtc <= until)
                .Where(b => !_db.Messages.Any(m => m.BookingId == b.BookingId && m.Kind == MessageKind.Reminder))
                .ToListAsync();

            foreach (var booking in due)
                await QueueAndSendAsync(booking, MessageKind.Reminder, "Reminder: your appointment is at {0}.");

            return due.Count;
        }

        private async Task<Message?> QueueAndSendAsync(Booking booking, MessageKind kind, string template)
        {
            var client = await _db.Clients.SingleAsync(c => c.ClientId == booking.ClientId);
            var location = await _db.Locations.SingleAsync(l => l.LocationID == booking.LocationId);

            // NTF-06: never use a channel the client has opted out of.
            var channel = ChooseChannel(client);
            if (channel is null)
                return null;

            var address = (channel == MessageChannel.Email ? client.Email : client.Phone) ?? string.Empty;

            // NTF-05: only the time and place go into the message. No service name or health detail.
            var localStart = TimeZoneInfo.ConvertTimeFromUtc(
                booking.StartUtc, TimeZoneInfo.FindSystemTimeZoneById(location.TimeZone));
            var when = $"{localStart:MMM d, yyyy h:mm tt} at {location.Name}";

            var message = new Message
            {
                MessageId = Guid.NewGuid(),
                BusinessId = booking.BusinessId,
                ClientId = client.ClientId,
                BookingId = booking.BookingId,
                Channel = channel.Value,
                Kind = kind,
                Status = MessageStatus.Queued,
                Body = string.Format(template, when),
                CreatedAtUtc = DateTime.UtcNow
            };

            _db.Messages.Add(message);
            await _db.SaveChangesAsync();

            var subject = SubjectFor(kind);

            // The receipt is only for confirmation emails, not reminders or texts.
            EmailAttachment? attachment = null;
            if (kind == MessageKind.Confirmation && channel == MessageChannel.Email)
                attachment = await BuildReceiptAsync(booking, client, location);

            await TrySendAsync(message, address, subject, attachment);
            return message;
        }

        private async Task<EmailAttachment?> BuildReceiptAsync(Booking booking, Client client, Location location)
        {
            try
            {
                await _db.Entry(booking).Reference(b => b.Service).LoadAsync();
                await _db.Entry(booking).Reference(b => b.Provider).LoadAsync();

                var businessName = await _db.Businesses.IgnoreQueryFilters()
                    .Where(b => b.BusinessID == booking.BusinessId)
                    .Select(b => b.DisplayName)
                    .SingleAsync();

                var localStart = TimeZoneInfo.ConvertTimeFromUtc(
                    booking.StartUtc, TimeZoneInfo.FindSystemTimeZoneById(location.TimeZone));

                var code = booking.BookingId.ToString()[..8].ToUpperInvariant();

                var pdf = ReceiptPdf.Build(new ReceiptData(
                    businessName,
                    code,
                    $"{client.FirstName} {client.LastName}",
                    booking.Service?.Name ?? "Service",
                    booking.Provider?.DisplayName ?? "Our team",
                    location.Name,
                    localStart,
                    booking.Service?.DurationMinutes ?? (int)(booking.EndUtc - booking.StartUtc).TotalMinutes,
                    booking.Service?.PriceCents ?? 0,
                    booking.Service?.CancellationWindowHours ?? 24));

                return new EmailAttachment($"Receipt-{code}.pdf", pdf, "application/pdf");
            }
            catch (Exception ex)
            {
                // If the receipt fails, the confirmation email still goes out without it.
                Console.WriteLine($"Receipt PDF failed: {ex.Message}");
                return null;
            }
        }

        private static string SubjectFor(MessageKind kind) =>
            kind == MessageKind.Confirmation ? "Your appointment is confirmed" : "Appointment reminder";

        private static MessageChannel? ChooseChannel(Client client)
        {
            if (client.EmailOptOutAtUtc is null && !string.IsNullOrWhiteSpace(client.Email))
                return MessageChannel.Email;

            // Texts need written consent (COM-05).
            if (client.SmsConsentAtUtc is not null && !string.IsNullOrWhiteSpace(client.Phone))
                return MessageChannel.Text;

            return null;
        }

        private async Task TrySendAsync(Message message, string address, string subject, EmailAttachment? attachment)
        {
            while (true)
            {
                try
                {
                    if (message.Channel == MessageChannel.Email)
                        await _sender.SendEmailAsync(address, subject, message.Body, attachment);
                    else
                        await _sender.SendTextAsync(address, message.Body);

                    message.Status = MessageStatus.Sent;
                    message.SentAtUtc = DateTime.UtcNow;
                    break;
                }
                catch (Exception ex)
                {
                    message.LastError = ex.Message;

                    if (message.RetryCount >= MaxRetries)
                    {
                        // NTF-03: failed after the retries; listed for manual follow-up (3.2.13.5).
                        message.Status = MessageStatus.Failed;
                        break;
                    }

                    message.RetryCount++;
                }
            }

            await _db.SaveChangesAsync();
        }
    }
}