using System.ComponentModel.DataAnnotations;

namespace CoOrderSystem.Core.Entities
{
    public class User : BaseEntity
    {
        [Required]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;
        
        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;
        
        [Required]
        [StringLength(100)]
        public string PasswordHash { get; set; } = string.Empty;
        
        // Simplified to just a boolean flag
        public bool IsAdmin { get; set; } = false;
        
        // Active status
        public bool IsActive { get; set; } = true;
    }
}