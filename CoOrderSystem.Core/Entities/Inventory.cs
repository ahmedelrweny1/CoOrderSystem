using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoOrderSystem.Core.Entities
{
    public class Inventory : BaseEntity
    {
        [Required]
        public int ProductId { get; set; }
        
        [ForeignKey("ProductId")]
        public Product Product { get; set; }
        
        [Required]
        public int WarehouseId { get; set; }
        
        [ForeignKey("WarehouseId")]
        public Warehouse Warehouse { get; set; }
        
        [Required]
        public int Quantity { get; set; }
        
        [Required]
        public int ReorderLevel { get; set; } = 10;
        
        [StringLength(100)]
        public string Location { get; set; } = "Default";
        
        [Required]
        public bool IsActive { get; set; } = true;
    }
}
