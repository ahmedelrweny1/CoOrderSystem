using System.Collections.Generic;
using System.Threading.Tasks;
using CoOrderSystem.Core.Entities;

namespace CoOrderSystem.Core.Interfaces
{
    public interface IProductRepository : IRepository<Product>
    {
        Task<IEnumerable<Product>> GetAvailableProductsAsync();
        Task<bool> UpdateStockAsync(int productId, int quantity);
    }
}