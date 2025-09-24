using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using CoOrderSystem.API.Data;
using CoOrderSystem.Core.Entities;
using CoOrderSystem.Core.Interfaces;

namespace CoOrderSystem.API.Repositories
{
    public class ShippingProviderRepository : Repository<ShippingProvider>, IShippingProviderRepository
    {
        public ShippingProviderRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<ShippingProvider>> GetActiveProvidersAsync()
        {
            return await _dbSet.Where(p => p.IsActive).ToListAsync();
        }
    }
}
