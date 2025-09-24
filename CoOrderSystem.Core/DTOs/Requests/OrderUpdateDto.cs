using System.ComponentModel.DataAnnotations;

namespace CoOrderSystem.Core.DTOs.Requests
{
    public class OrderUpdateDto
    {
        [Required(ErrorMessage = "Order ID is required")]
        public int Id { get; set; }
        
        [StringLength(200)]
        public string ShippingStreet { get; set; } = string.Empty;
        
        [StringLength(50)]
        public string ShippingCity { get; set; } = string.Empty;
        
        [StringLength(50)]
        public string ShippingState { get; set; } = string.Empty;
        
        [StringLength(20)]
        public string ShippingPostalCode { get; set; } = string.Empty;
        
        [StringLength(50)]
        public string ShippingCountry { get; set; } = "Saudi Arabia";
        
        [Range(0, double.MaxValue)]
        public decimal ShippingAmount { get; set; } = 0;
        
        [Range(0, double.MaxValue)]
        public decimal DiscountAmount { get; set; } = 0;
        
        [StringLength(1000)]
        public string? Notes { get; set; }
    }
}
