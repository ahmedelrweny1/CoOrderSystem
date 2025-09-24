using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using CoOrderSystem.API.Data;
using CoOrderSystem.Core.Entities;
using CoOrderSystem.Core.Enums;
using CoOrderSystem.Core.Interfaces;

namespace CoOrderSystem.API.Repositories
{
    public class InventoryMovementRepository : Repository<InventoryMovement>, IInventoryMovementRepository
    {
        private readonly IInventoryRepository _inventoryRepository;
        
        public InventoryMovementRepository(ApplicationDbContext context, IInventoryRepository inventoryRepository) : base(context)
        {
            _inventoryRepository = inventoryRepository;
        }

        public async Task<IEnumerable<InventoryMovement>> GetByProductAsync(int productId)
        {
            return await _dbSet
                .Include(m => m.Warehouse)
                .Include(m => m.Product)
                .Where(m => m.ProductId == productId)
                .OrderByDescending(m => m.MovementDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<InventoryMovement>> GetByWarehouseAsync(int warehouseId)
        {
            return await _dbSet
                .Include(m => m.Warehouse)
                .Include(m => m.Product)
                .Where(m => m.WarehouseId == warehouseId)
                .OrderByDescending(m => m.MovementDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<InventoryMovement>> GetByOrderAsync(int orderId)
        {
            return await _dbSet
                .Include(m => m.Warehouse)
                .Include(m => m.Product)
                .Where(m => m.OrderId == orderId)
                .OrderByDescending(m => m.MovementDate)
                .ToListAsync();
        }
        
        public async Task<IEnumerable<InventoryMovement>> GetMovementsByOrderIdAsync(int orderId)
        {
            return await _dbSet
                .Include(m => m.Warehouse)
                .Include(m => m.Product)
                .Where(m => m.OrderId == orderId)
                .OrderByDescending(m => m.MovementDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<InventoryMovement>> GetByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _dbSet
                .Include(m => m.Warehouse)
                .Include(m => m.Product)
                .Where(m => m.MovementDate >= startDate && m.MovementDate <= endDate)
                .OrderByDescending(m => m.MovementDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<InventoryMovement>> GetByMovementTypeAsync(MovementType movementType)
        {
            return await _dbSet
                .Include(m => m.Warehouse)
                .Include(m => m.Product)
                .Where(m => m.MovementType == movementType)
                .OrderByDescending(m => m.MovementDate)
                .ToListAsync();
        }

        public async Task<InventoryMovement> RecordMovementAsync(InventoryMovement movement)
        {
            // Add the movement record
            await _dbSet.AddAsync(movement);
            
            // Update the inventory quantity based on movement type
            int quantityChange = 0;
            
            switch (movement.MovementType)
            {
                case MovementType.StockIn:
                    quantityChange = movement.Quantity;
                    break;
                case MovementType.StockOut:
                    quantityChange = -movement.Quantity;
                    break;
                case MovementType.Adjustment:
                    quantityChange = movement.Quantity; // Can be positive or negative
                    break;
                case MovementType.Transfer:
                    // For transfers, decrease source inventory and increase destination
                    if (movement.DestinationWarehouseId.HasValue)
                    {
                        // Reduce from source warehouse
                        await _inventoryRepository.UpdateQuantityAsync(movement.ProductId, movement.WarehouseId, -movement.Quantity);
                        
                        // Add to destination warehouse
                        await _inventoryRepository.UpdateQuantityAsync(movement.ProductId, movement.DestinationWarehouseId.Value, movement.Quantity);
                        
                        // For transfers, we don't need to change the quantity again below
                        quantityChange = 0;
                    }
                    break;
                case MovementType.Returned:
                    quantityChange = movement.Quantity;
                    break;
                case MovementType.Damaged:
                    quantityChange = -movement.Quantity;
                    break;
            }
            
            // Update inventory for non-transfer movements
            if (quantityChange != 0)
            {
                await _inventoryRepository.UpdateQuantityAsync(movement.ProductId, movement.WarehouseId, quantityChange);
            }
            
            await _context.SaveChangesAsync();
            return movement;
        }
    }
}