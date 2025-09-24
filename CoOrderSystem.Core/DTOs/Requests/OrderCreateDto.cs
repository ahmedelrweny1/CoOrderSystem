using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using CoOrderSystem.Core.Enums;

namespace CoOrderSystem.Core.DTOs.Requests
{
    public class OrderCreateDto
    {
        [Required(ErrorMessage = "Customer ID is required")]
        public int CustomerId { get; set; }
        
        [StringLength(200)]
        public string? ShippingStreet { get; set; }
        
        [StringLength(50)]
        public string? ShippingCity { get; set; }
        
        [StringLength(50)]
        public string? ShippingState { get; set; }
        
        [StringLength(20)]
        public string? ShippingPostalCode { get; set; }
        
        [StringLength(50)]
        public string? ShippingCountry { get; set; }
        
        public decimal ShippingAmount { get; set; } = 0;
        
        public decimal DiscountAmount { get; set; } = 0;
        
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.COD;
        
        public int? ShippingProviderId { get; set; }
        
        [StringLength(1000)]
        public string? Notes { get; set; }

        [Required(ErrorMessage = "At least one order item is required")]
        public List<OrderItemCreateDto> OrderItems { get; set; } = new List<OrderItemCreateDto>();
    }

    public class OrderItemCreateDto
    {
        [Required(ErrorMessage = "Product ID is required")]
        public int ProductId { get; set; }
        
        [Required(ErrorMessage = "Quantity is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public int Quantity { get; set; }
        
        [Range(0, 100, ErrorMessage = "Discount must be between 0 and 100 percent")]
        public decimal? DiscountPercentage { get; set; }
        
        [StringLength(500)]
        public string? Notes { get; set; }
    }
}