using System;
using System.Collections.Generic;

namespace CoOrderSystem.Core.DTOs.Responses
{
    public class OrderDto
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public DateTime? RequiredDate { get; set; }
        public DateTime? ShippedDate { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public string OrderStatus { get; set; } = string.Empty;
        public string ShippingAddress { get; set; } = string.Empty;
        public decimal SubTotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal ShippingAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public string Currency { get; set; } = "SAR";
        public string PaymentMethod { get; set; } = "COD";
        public string PaymentStatus { get; set; } = string.Empty;
        public DateTime? PaymentReceivedDate { get; set; }
        public decimal? AmountReceived { get; set; }
        public int? ShippingProviderId { get; set; }
        public string? ShippingProviderName { get; set; }
        public string? ExternalSystemName { get; set; }
        public string? TrackingCode { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public List<OrderItemDto> OrderItems { get; set; } = new List<OrderItemDto>();
    }

    public class OrderItemDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductSku { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public string Currency { get; set; } = "SAR";
        public decimal? DiscountPercentage { get; set; }
        public decimal LineTotal { get; set; }
        public string Notes { get; set; } = string.Empty;
    }
}