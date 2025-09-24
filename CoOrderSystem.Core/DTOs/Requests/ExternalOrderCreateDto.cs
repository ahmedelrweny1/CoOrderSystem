using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CoOrderSystem.Core.DTOs.Requests
{
    /// <summary>
    /// Data transfer object for creating external orders
    /// </summary>
    public class ExternalOrderCreateDto
    {
        /// <summary>
        /// The ID of the external system (e.g., Shopify, WooCommerce)
        /// </summary>
        [Required(ErrorMessage = "External system ID is required")]
        public int ExternalSystemId { get; set; }
        
        /// <summary>
        /// The unique order identifier in the external system
        /// </summary>
        [Required(ErrorMessage = "External order key is required")]
        [StringLength(100, ErrorMessage = "External order key cannot exceed 100 characters")]
        public string ExternalOrderKey { get; set; } = string.Empty;
        
        /// <summary>
        /// The complete order data as received from the external system in JSON format
        /// Optional in dev: defaults to "{}" when not provided
        /// </summary>
        public string? RawJson { get; set; }
        
        /// <summary>
        /// Current status of the external order
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Status { get; set; }
        
        /// <summary>
        /// When the order was processed
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public System.DateTime? ProcessedAt { get; set; }
        
        /// <summary>
        /// Error message if processing failed
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ErrorMessage { get; set; }
        
        /// <summary>
        /// ID of the internal order created from this external order
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? OrderId { get; set; }
    }
}