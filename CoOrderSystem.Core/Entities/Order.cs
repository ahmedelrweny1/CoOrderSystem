using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CoOrderSystem.Core.Enums;

namespace CoOrderSystem.Core.Entities
{
    public class Order : BaseEntity
    {
        [StringLength(50)]
        public string? OrderNumber { get; set; }

        public int? ExternalOrderId { get; set; }
        
        [ForeignKey("ExternalOrderId")]
        public ExternalOrder? ExternalOrder { get; set; }

        [Required]
        public int CustomerId { get; set; }

        [ForeignKey("CustomerId")]
        public Customer Customer { get; set; } = null!;

        [Required]
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        public DateTime? RequiredDate { get; set; }

        public DateTime? ShippedDate { get; set; }

        public DateTime? DeliveredDate { get; set; }

        [Required]
        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        [StringLength(20)]
        public string Priority { get; set; } = "Normal";

        [StringLength(200)]
        public string ShippingStreet { get; set; } = string.Empty;

        [StringLength(50)]
        public string ShippingCity { get; set; } = string.Empty;

        [StringLength(50)]
        public string ShippingState { get; set; } = string.Empty;

        [StringLength(20)]
        public string ShippingPostalCode { get; set; } = string.Empty;

        [StringLength(50)]
        public string ShippingCountry { get; set; } = "Saudi Arabia";

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal SubTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TaxAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ShippingAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountAmount { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [StringLength(3)]
        public string Currency { get; set; } = "SAR";

        [Required]
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.COD;

        [Required]
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

        public DateTime? PaymentReceivedDate { get; set; }

        public int? PaymentReceivedByUserId { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? AmountReceived { get; set; }

        [StringLength(100)]
        public string? TrackingCode { get; set; }

        public int? ShippingProviderId { get; set; }
        
        [ForeignKey("ShippingProviderId")]
        public ShippingProvider? ShippingProvider { get; set; }

        [StringLength(1000)]
        public string? Notes { get; set; }

        public virtual ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    }
}