using System.Net;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace Wellness_Center_Management_System_Class_Project.Services
{
    // Email goes through SMTP and texts go through Twilio. Each channel prints to the console if it isn't configured.
    public class ProviderMessageSender : IMessageSender
    {
        private static readonly HttpClient Http = new();
        private readonly IConfiguration _config;

        public ProviderMessageSender(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendEmailAsync(string to, string subject, string body, EmailAttachment? attachment)
        {
            var email = _config.GetSection("Email");
            var host = email["Host"];

            if (string.IsNullOrWhiteSpace(host))
            {
                var note = attachment is null ? string.Empty : $" [attached: {attachment.FileName}]";
                Console.WriteLine($"[email to {to}] {subject}: {body}{note}");
                return;
            }

            var port = int.TryParse(email["Port"], out var parsedPort) ? parsedPort : 25;
            var useSsl = bool.TryParse(email["EnableSsl"], out var ssl) && ssl;

            using var message = new MailMessage(email["From"] ?? "no-reply@wms.local", to, subject, body);

            if (attachment is not null)
                message.Attachments.Add(new Attachment(new MemoryStream(attachment.Content), attachment.FileName, attachment.ContentType));

            using var smtp = new SmtpClient(host, port)
            {
                EnableSsl = useSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };

            if (!string.IsNullOrWhiteSpace(email["Username"]))
                smtp.Credentials = new NetworkCredential(email["Username"], email["Password"]);

            await smtp.SendMailAsync(message);
        }

        public async Task SendTextAsync(string to, string body)
        {
            var sms = _config.GetSection("Sms");
            var sid = sms["AccountSid"];

            if (string.IsNullOrWhiteSpace(sid))
            {
                Console.WriteLine($"[text to {to}] {body}");
                return;
            }

            // Twilio needs E.164 numbers like +17015550101. A 10-digit US number gets +1 added.
            var digits = new string(to.Where(char.IsDigit).ToArray());
            var e164 = digits.Length == 10 ? "+1" + digits : "+" + digits;

            using var request = new HttpRequestMessage(HttpMethod.Post,
                $"https://api.twilio.com/2010-04-01/Accounts/{sid}/Messages.json");

            var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{sid}:{sms["AuthToken"]}"));
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["To"] = e164,
                ["From"] = sms["From"] ?? string.Empty,
                ["Body"] = body
            });

            using var response = await Http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                var reason = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException($"Twilio returned {(int)response.StatusCode}: {reason}");
            }
        }
    }
}