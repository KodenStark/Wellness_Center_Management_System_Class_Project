using System.ComponentModel.DataAnnotations;

namespace Wellness_Center_Management_System_Class_Project.Models
{
    // A product or supply the business keeps on hand at one location.
    public class InventoryItem
    {
        public Guid InventoryItemId { get; set; }
        public Guid BusinessId { get; set; }
        public Business? Business { get; set; }
        public Guid LocationId { get; set; }
        public Location? Location { get; set; }

        [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;
        [MaxLength(50)] public string? Sku { get; set; }
        [Required, MaxLength(50)] public string Category { get; set; } = string.Empty;   // e.g. Massage Supplies, Retail, Cleaning
        [MaxLength(500)] public string? Description { get; set; }
        [MaxLength(100)] public string? Supplier { get; set; }

        [Required, MaxLength(20)] public string Unit { get; set; } = "each";   // what one unit is: bottle, box, each...
        public int QuantityOnHand { get; set; }
        public int ReorderLevel { get; set; }      // at or below this, the item shows as low stock
        public long UnitCostCents { get; set; }    // what the business pays per unit, in cents

        public DateTime? LastRestockedUtc { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
