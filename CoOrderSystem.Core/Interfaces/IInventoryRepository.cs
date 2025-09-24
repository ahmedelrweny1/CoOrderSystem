using System.Collections.Generic;
using System.Threading.Tasks;
using CoOrderSystem.Core.Entities;

namespace CoOrderSystem.Core.Interfaces
{
    public interface IInventoryRepository : IRepository<Inventory>
    {
        Task<Inventory> GetByProductAndWarehouseAsync(int productId, int warehouseId);
        Task<IEnumerable<Inventory>> GetByProductAsync(int productId);
        Task<IEnumerable<Inventory>> GetByWarehouseAsync(int warehouseId);
        Task<IEnumerable<Inventory>> GetLowStockAsync();
        Task<bool> UpdateQuantityAsync(int productId, int warehouseId, int quantity);
    }
}
