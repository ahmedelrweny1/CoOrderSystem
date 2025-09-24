using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoOrderSystem.Core.Entities
{
    public class OrderItem : BaseEntity
    {
        [Required]
        public int OrderId { get; set; }
        
        [ForeignKey("OrderId")]
        public Order Order { get; set; } = null!;
        
        [Required]
        public int ProductId { get; set; }
        
        [ForeignKey("ProductId")]
        public Product Product { get; set; } = null!;
        
        [StringLength(50)]
        public string ProductSku { get; set; } = string.Empty;
        
        [Required]
        [StringLength(100)]
        public string ProductName { get; set; } = string.Empty;
        
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public int Quantity { get; set; }
        
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }
        
        [StringLength(3)]
        public string Currency { get; set; } = "SAR";
        
        [Range(0, 100, ErrorMessage = "Discount must be between 0 and 100 percent")]
        public decimal? DiscountPercentage { get; set; }
        
        [StringLength(500)]
        public string? Notes { get; set; }
        
        [Column(TypeName = "decimal(18,2)")]
        public decimal LineTotal { get; set; }

        [NotMapped]
        public decimal CalculateLineTotal
        {
            get
            {
                if (DiscountPercentage.HasValue)
                    return Quantity * UnitPrice * (1 - (DiscountPercentage.Value / 100));
                else
                    return Quantity * UnitPrice;
            }
        }
    }
}