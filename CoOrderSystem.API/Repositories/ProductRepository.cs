using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using CoOrderSystem.API.Data;
using CoOrderSystem.Core.Entities;
using CoOrderSystem.Core.Interfaces;

namespace CoOrderSystem.API.Repositories
{
    public class ProductRepository : Repository<Product>, IProductRepository
    {
        public ProductRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Product>> GetAvailableProductsAsync()
        {
            return await _dbSet.Where(p => p.IsActive).ToListAsync();
        }

        public async Task<bool> UpdateStockAsync(int productId, int quantity)
        {
            // This method is simplified - in a real application, you'd update inventory
            var product = await _dbSet.FindAsync(productId);
            
            if (product == null)
                return false;
            
            // In this simple version, we just ensure the product is active
            if (!product.IsActive)
                return false;
            
            product.UpdatedAt = System.DateTime.UtcNow;
            
            await _context.SaveChangesAsync();
            return true;
        }
    }
}