using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoOrderSystem.Core.Entities
{
    public class Product : BaseEntity
    {
        [StringLength(100)]
        public string? ExternalProductId { get; set; }

        [StringLength(50)]
        public string? ExternalSku { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string SKU { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public int? CategoryId { get; set; }

        [StringLength(100)]
        public string? Brand { get; set; }

        [StringLength(100)]
        public string? DropShippingProvider { get; set; }

        [StringLength(20)]
        public string UnitOfMeasure { get; set; } = "piece";

        public decimal? Weight { get; set; }

        [StringLength(50)]
        public string? Dimensions { get; set; }

        [StringLength(255)]
        public string? ImageUrl { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal BasePrice { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal CostPrice { get; set; }
        
        [StringLength(3)]
        public string Currency { get; set; } = "SAR";

        public bool IsActive { get; set; } = true;
        
        // Track if product needs to be reordered
        public bool NeedsReorder { get; set; } = false;

        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        
        public ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();
        
        public ICollection<InventoryMovement> InventoryMovements { get; set; } = new List<InventoryMovement>();
    }
}