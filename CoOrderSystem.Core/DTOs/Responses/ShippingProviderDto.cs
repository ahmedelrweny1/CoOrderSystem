using System;

namespace CoOrderSystem.Core.DTOs.Responses
{
    public class ShippingProviderDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string WebsiteUrl { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string TrackingUrlTemplate { get; set; } = string.Empty;
        public decimal BaseFee { get; set; }
        public decimal RatePerKg { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
