using System.ComponentModel.DataAnnotations;
using CoOrderSystem.Core.Enums;

namespace CoOrderSystem.Core.DTOs.Requests
{
    public class InventoryMovementCreateDto
    {
        [Required(ErrorMessage = "Product ID is required")]
        public int ProductId { get; set; }
        
        [Required(ErrorMessage = "Warehouse ID is required")]
        public int WarehouseId { get; set; }
        
        // Only required for transfer movement type
        public int? DestinationWarehouseId { get; set; }
        
        [Required(ErrorMessage = "Movement type is required")]
        public MovementType MovementType { get; set; }
        
        [Required(ErrorMessage = "Quantity is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be positive")]
        public int Quantity { get; set; }
        
        [StringLength(500, ErrorMessage = "Reason cannot be longer than 500 characters")]
        public string Reason { get; set; }
        
        public int? OrderId { get; set; }
        
        [StringLength(50, ErrorMessage = "Reference number cannot be longer than 50 characters")]
        public string ReferenceNumber { get; set; }
    }
}
