using System.Collections.Generic;
using System.Threading.Tasks;
using CoOrderSystem.Core.Entities;

namespace CoOrderSystem.Core.Interfaces
{
    public interface IWarehouseRepository : IRepository<Warehouse>
    {
        Task<IEnumerable<Warehouse>> GetActiveWarehousesAsync();
    }
}
