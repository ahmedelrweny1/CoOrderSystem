using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using CoOrderSystem.API.Data;
using CoOrderSystem.Core.Entities;
using CoOrderSystem.Core.Interfaces;

namespace CoOrderSystem.API.Repositories
{
    public class InventoryRepository : Repository<Inventory>, IInventoryRepository
    {
        public InventoryRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Inventory> GetByProductAndWarehouseAsync(int productId, int warehouseId)
        {
            return await _dbSet
                .FirstOrDefaultAsync(i => i.ProductId == productId && i.WarehouseId == warehouseId);
        }

        public async Task<IEnumerable<Inventory>> GetByProductAsync(int productId)
        {
            return await _dbSet
                .Include(i => i.Warehouse)
                .Where(i => i.ProductId == productId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Inventory>> GetByWarehouseAsync(int warehouseId)
        {
            return await _dbSet
                .Include(i => i.Product)
                .Where(i => i.WarehouseId == warehouseId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Inventory>> GetLowStockAsync()
        {
            return await _dbSet
                .Include(i => i.Product)
                .Include(i => i.Warehouse)
                .Where(i => i.Quantity <= i.ReorderLevel && i.IsActive)
                .ToListAsync();
        }

        public async Task<bool> UpdateQuantityAsync(int productId, int warehouseId, int quantity)
        {
            var inventory = await GetByProductAndWarehouseAsync(productId, warehouseId);
            
            if (inventory == null)
            {
                // If inventory record doesn't exist, create it
                inventory = new Inventory
                {
                    ProductId = productId,
                    WarehouseId = warehouseId,
                    Quantity = quantity > 0 ? quantity : 0
                };
                await _context.Inventories.AddAsync(inventory);
            }
            else
            {
                // Update existing inventory
                inventory.Quantity += quantity;
                
                // Ensure quantity is never negative
                if (inventory.Quantity < 0)
                {
                    inventory.Quantity = 0;
                }
                
                // Check if reordering is needed
                if (inventory.Quantity <= inventory.ReorderLevel)
                {
                    var product = await _context.Products.FindAsync(productId);
                    if (product != null)
                    {
                        product.NeedsReorder = true;
                        _context.Products.Update(product);
                    }
                }
                
                _context.Inventories.Update(inventory);
            }
            
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
