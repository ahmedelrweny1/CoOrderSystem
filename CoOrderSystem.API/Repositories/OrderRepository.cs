using Microsoft.EntityFrameworkCore;
using CoOrderSystem.API.Data;
using CoOrderSystem.Core.Entities;
using CoOrderSystem.Core.Interfaces;

namespace CoOrderSystem.API.Repositories
{
    public class OrderRepository : Repository<Order>, IOrderRepository
    {
        public OrderRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Order>> GetOrdersByCustomerAsync(int customerId)
        {
            return await _dbSet
                .Where(o => o.CustomerId == customerId)
                .Include(o => o.Customer)
                .ToListAsync();
        }

        public async Task<IEnumerable<Order>> GetOrdersByExternalSystemAsync(int externalSystemId)
        {
            return await _dbSet
                .Include(o => o.ExternalOrder)
                    .ThenInclude(eo => eo.ExternalSystem)
                .Where(o => o.ExternalOrder != null && o.ExternalOrder.ExternalSystemId == externalSystemId)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
        }

        public async Task<Order> GetOrderWithItemsAsync(int orderId)
        {
            return await _dbSet
                .Include(o => o.Customer)
                .Include(o => o.ExternalOrder)
                    .ThenInclude(eo => eo.ExternalSystem)
                .Include(o => o.Items)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId);

        }
    }
}
