using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using CoOrderSystem.Core.Enums;

namespace CoOrderSystem.Core.Entities
{
    public class ExternalSystem : BaseEntity
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public ExternalSystemType SystemType { get; set; }

        [StringLength(255)]
        public string? ApiEndpoint { get; set; }

        [StringLength(255)]
        public string? ApiKey { get; set; }

        [StringLength(255)]
        public string? WebhookSecret { get; set; }

        public bool IsActive { get; set; } = true;

        [StringLength(500)]
        public string? Notes { get; set; }

        public ICollection<ExternalOrder> ExternalOrders { get; set; } = new List<ExternalOrder>();
    }
}