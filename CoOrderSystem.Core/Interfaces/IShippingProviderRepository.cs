using System.Collections.Generic;
using System.Threading.Tasks;
using CoOrderSystem.Core.Entities;

namespace CoOrderSystem.Core.Interfaces
{
    public interface IShippingProviderRepository : IRepository<ShippingProvider>
    {
        Task<IEnumerable<ShippingProvider>> GetActiveProvidersAsync();
    }
}
