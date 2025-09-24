using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CoOrderSystem.Core.Entities;
using CoOrderSystem.Core.Enums;

namespace CoOrderSystem.Core.Interfaces
{
    public interface IInventoryMovementRepository : IRepository<InventoryMovement>
    {
        Task<IEnumerable<InventoryMovement>> GetByProductAsync(int productId);
        Task<IEnumerable<InventoryMovement>> GetByWarehouseAsync(int warehouseId);
        Task<IEnumerable<InventoryMovement>> GetByOrderAsync(int orderId);
        Task<IEnumerable<InventoryMovement>> GetMovementsByOrderIdAsync(int orderId);
        Task<IEnumerable<InventoryMovement>> GetByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<IEnumerable<InventoryMovement>> GetByMovementTypeAsync(MovementType movementType);
        Task<InventoryMovement> RecordMovementAsync(InventoryMovement movement);
    }
}