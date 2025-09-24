using System;

namespace CoOrderSystem.Core.DTOs.Responses
{
    public class ExternalOrderDto
    {
        public int Id { get; set; }
        public int ExternalSystemId { get; set; }
        public string ExternalSystemName { get; set; } = string.Empty;
        public string ExternalOrderKey { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime? ProcessedAt { get; set; }
        public string? ErrorMessage { get; set; }
        public int? OrderId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
