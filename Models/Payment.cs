using System.ComponentModel.DataAnnotations;
using static Wellness_Center_Management_System_Class_Project.Models.Enums;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    /// <summary>
    /// One payment attempt (POS-01 to POS-05). Card details never reach WMS: only the
    /// payment processor's references are stored (PR 28, SW-01, INV-01).
    /// </summary>
    public class Payment
    {
        public Guid PaymentId { get; set; }
        public Guid BusinessId { get; set; }
        public Business? Business { get; set; }
        public Guid LocationId { get; set; }
        public Location? Location { get; set; }
        public Guid ClientId { get; set; }
        public Client? Client { get; set; }
        public Guid? BookingId { get; set; }
        public Booking? Booking { get; set; }

        public long AmountCents { get; set; }
        [Required, MaxLength(3)] public string Currency { get; set; } = "usd";
        public PaymentMethod Method { get; set; }
        public PaymentPurpose Purpose { get; set; }
        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        /// <summary>The processor's ID for this charge (e.g. a Stripe PaymentIntent ID). Never a card number.</summary>
        [MaxLength(255)] public string? ProcessorReference { get; set; }

        /// <summary>The processor's token for the saved card or wallet used. Never a card number.</summary>
        [MaxLength(255)] public string? PaymentMethodToken { get; set; }

        /// <summary>Sent with every charge attempt so a retry can never charge twice (Section 3.1.6).</summary>
        [Required, MaxLength(100)] public string IdempotencyKey { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>Cash handed over, for cash payments (POS-02).</summary>
        public long? CashReceivedCents { get; set; }

        [MaxLength(500)] public string? FailureReason { get; set; }

        public Guid? CreatedByAccountId { get; set; }
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAtUtc { get; set; }
    }
}
