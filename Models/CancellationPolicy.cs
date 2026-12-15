using System.ComponentModel.DataAnnotations;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    /// <summary>
    /// A business's cancellation, deposit and no-show rules (CXL-01 to CXL-05, SCR-08).
    /// One per business. WMS only enforces these terms; the business decides them (PR 36).
    /// </summary>
    public class CancellationPolicy
    {
        public Guid CancellationPolicyId { get; set; }
        public Guid BusinessId { get; set; }
        public Business? Business { get; set; }

        /// <summary>Hours before the start time after which a cancellation counts as late.</summary>
        [Range(0, 720)] public int CancellationWindowHours { get; set; } = 24;

        /// <summary>Deposit collected at booking (CXL-02). Null or 0 means no deposit.</summary>
        public long? DepositCents { get; set; }

        /// <summary>Fee charged to the card on file for a no-show (CXL-04). Null or 0 means no fee.</summary>
        public long? NoShowFeeCents { get; set; }

        /// <summary>Clients must save a card before booking (CXL-03).</summary>
        public bool RequireCardOnFile { get; set; }

        /// <summary>The policy wording shown to clients before they book or pay (UI-05).</summary>
        [MaxLength(4000)] public string PolicyText { get; set; } = string.Empty;

        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
