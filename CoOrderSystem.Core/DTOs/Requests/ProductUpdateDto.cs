using System.ComponentModel.DataAnnotations;

namespace CoOrderSystem.Core.DTOs.Requests
{
    public class ProductUpdateDto
    {
        [Required(ErrorMessage = "Id is required")]
        public int Id { get; set; }
        
        [Required(ErrorMessage = "Name is required")]
        [StringLength(100, ErrorMessage = "Name cannot be longer than 100 characters")]
        public string Name { get; set; } = string.Empty;
        
        [StringLength(500, ErrorMessage = "Description cannot be longer than 500 characters")]
        public string? Description { get; set; }
        
        [Required(ErrorMessage = "Price is required")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than 0")]
        public decimal Price { get; set; }
        
        [Required(ErrorMessage = "SKU is required")]
        [StringLength(50, ErrorMessage = "SKU cannot be longer than 50 characters")]
        public string SKU { get; set; } = string.Empty;
        
        public bool IsActive { get; set; } = true;
    }
}