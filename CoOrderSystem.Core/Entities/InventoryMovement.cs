using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CoOrderSystem.Core.Enums;

namespace CoOrderSystem.Core.Entities
{
    public class InventoryMovement : BaseEntity
    {
        [Required]
        public int ProductId { get; set; }
        
        [ForeignKey("ProductId")]
        public Product Product { get; set; }
        
        [Required]
        public int WarehouseId { get; set; }
        
        [ForeignKey("WarehouseId")]
        public Warehouse Warehouse { get; set; }
        
        // Used in case of transfers between warehouses
        public int? DestinationWarehouseId { get; set; }
        
        [ForeignKey("DestinationWarehouseId")]
        public Warehouse DestinationWarehouse { get; set; }
        
        [Required]
        public MovementType MovementType { get; set; }
        
        [Required]
        public int Quantity { get; set; }
        
        [StringLength(500)]
        public string Reason { get; set; }
        
        // For associating with orders
        public int? OrderId { get; set; }
        
        [ForeignKey("OrderId")]
        public Order Order { get; set; }
        
        // Reference document number
        [StringLength(50)]
        public string ReferenceNumber { get; set; }
        
        [Required]
        public DateTime MovementDate { get; set; } = DateTime.UtcNow;
    }
}
