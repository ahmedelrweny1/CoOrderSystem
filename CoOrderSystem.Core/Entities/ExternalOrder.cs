using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoOrderSystem.Core.Entities
{
    public class ExternalOrder : BaseEntity
    {
        [Required]
        public int ExternalSystemId { get; set; }

        [ForeignKey("ExternalSystemId")]
        public ExternalSystem ExternalSystem { get; set; } = null!;

        [Required]
        [StringLength(100)]
        public string ExternalOrderKey { get; set; } = string.Empty;

        [Required]
        public string RawJson { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Received";

        public DateTime? ProcessedAt { get; set; }

        [StringLength(500)]
        public string? ErrorMessage { get; set; }

        // Link is maintained via Order.ExternalOrderId (one-to-one)
    }
}