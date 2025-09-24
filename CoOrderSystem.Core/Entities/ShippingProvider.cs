using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CoOrderSystem.Core.Entities
{
    public class ShippingProvider : BaseEntity
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [StringLength(200)]
        public string? Description { get; set; }
        
        [StringLength(200)]
        public string? ApiEndpoint { get; set; }
        
        [StringLength(100)]
        public string? ApiKey { get; set; }
        
        [StringLength(100)]
        public string? AccountNumber { get; set; }
        
        [StringLength(20)]
        public string? Phone { get; set; }
        
        [StringLength(100)]
        public string? Email { get; set; }
        
        [StringLength(200)]
        public string? WebsiteUrl { get; set; }
        
        [StringLength(20)]
        public string? TrackingUrlTemplate { get; set; }
        
        public decimal BaseFee { get; set; }
        
        public decimal RatePerKg { get; set; }
        
        public bool IsActive { get; set; } = true;
        
        // Navigation property for orders using this shipping provider
        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
