using System.ComponentModel.DataAnnotations;

namespace CoOrderSystem.Core.DTOs.Requests
{
    public class ShippingProviderCreateDto
    {
        [Required(ErrorMessage = "Name is required")]
        [StringLength(100, ErrorMessage = "Name cannot be longer than 100 characters")]
        public string Name { get; set; } = string.Empty;
        
        [StringLength(200, ErrorMessage = "Description cannot be longer than 200 characters")]
        public string? Description { get; set; }
        
        [StringLength(200, ErrorMessage = "API endpoint cannot be longer than 200 characters")]
        public string? ApiEndpoint { get; set; }
        
        [StringLength(100, ErrorMessage = "API key cannot be longer than 100 characters")]
        public string? ApiKey { get; set; }
        
        [StringLength(100, ErrorMessage = "Account number cannot be longer than 100 characters")]
        public string? AccountNumber { get; set; }
        
        [Phone(ErrorMessage = "Invalid phone number")]
        [StringLength(20, ErrorMessage = "Phone number cannot be longer than 20 characters")]
        public string? Phone { get; set; }
        
        [EmailAddress(ErrorMessage = "Invalid email address")]
        [StringLength(100, ErrorMessage = "Email cannot be longer than 100 characters")]
        public string? Email { get; set; }
        
        [Url(ErrorMessage = "Invalid website URL")]
        [StringLength(200, ErrorMessage = "Website URL cannot be longer than 200 characters")]
        public string? WebsiteUrl { get; set; }
        
        [StringLength(20, ErrorMessage = "Tracking URL template cannot be longer than 20 characters")]
        public string? TrackingUrlTemplate { get; set; }
        
        [Range(0, 10000, ErrorMessage = "Base fee must be between 0 and 10000")]
        public decimal BaseFee { get; set; }
        
        [Range(0, 1000, ErrorMessage = "Rate per kg must be between 0 and 1000")]
        public decimal RatePerKg { get; set; }
        
        public bool IsActive { get; set; } = true;
    }
}
