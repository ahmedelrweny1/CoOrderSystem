using System.ComponentModel.DataAnnotations;

namespace CoOrderSystem.Core.DTOs.Requests
{
    public class InventoryCreateDto
    {
        [Required(ErrorMessage = "Product ID is required")]
        public int ProductId { get; set; }
        
        [Required(ErrorMessage = "Warehouse ID is required")]
        public int WarehouseId { get; set; }
        
        [Required(ErrorMessage = "Quantity is required")]
        [Range(0, int.MaxValue, ErrorMessage = "Quantity must be positive")]
        public int Quantity { get; set; }
        
        [Range(1, int.MaxValue, ErrorMessage = "Reorder level must be positive")]
        public int ReorderLevel { get; set; } = 10;
        
        [StringLength(100, ErrorMessage = "Location cannot be longer than 100 characters")]
        public string Location { get; set; } = "Default";
        
        public bool IsActive { get; set; } = true;
    }
}
