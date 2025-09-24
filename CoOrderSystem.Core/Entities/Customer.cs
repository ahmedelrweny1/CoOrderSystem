using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CoOrderSystem.Core.Entities
{
    public class Customer : BaseEntity
    {
        public string? ExternalCustomerId { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Phone { get; set; } = string.Empty;

        [EmailAddress]
        [StringLength(100)]
        public string? Email { get; set; }

        [StringLength(100)]
        public string? Government { get; set; }

        [StringLength(200)]
        public string Street { get; set; } = string.Empty;

        [StringLength(50)]
        public string City { get; set; } = string.Empty;

        [StringLength(50)]
        public string State { get; set; } = string.Empty;

        [StringLength(20)]
        public string PostalCode { get; set; } = string.Empty;

        [StringLength(50)]
        public string Country { get; set; } = "Saudi Arabia";

        [StringLength(50)]
        public string? TaxNumber { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}