using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using CoOrderSystem.API.Data;
using CoOrderSystem.Core.Entities;
using CoOrderSystem.Core.Interfaces;
using System.Linq;

namespace CoOrderSystem.API.Repositories
{
    public class CustomerRepository : Repository<Customer>, ICustomerRepository
    {
        public CustomerRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Customer> GetByEmailAsync(string email)
        {
            return await _dbSet.FirstOrDefaultAsync(c => c.Email == email);
        }

        // Override the DeleteAsync method to handle foreign key constraints
        public override async Task DeleteAsync(int id)
        {
            var customer = await _dbSet.FindAsync(id);
            if (customer == null)
            {
                return;
            }

            // Check if customer has any orders with related inventory movements
            var relatedOrders = await _context.Orders.Where(o => o.CustomerId == id).ToListAsync();
            if (relatedOrders.Any())
            {
                // If any inventory movements exist for these orders, block deletion for safety
                var orderIds = relatedOrders.Select(o => o.Id).ToList();
                var hasMovements = await _context.InventoryMovements.AnyAsync(m => m.OrderId != null && orderIds.Contains(m.OrderId.Value));
                if (hasMovements)
                {
                    throw new System.InvalidOperationException("Cannot delete customer: related orders have inventory movements. Cancel or reverse movements first.");
                }

                // Otherwise, delete order items then orders
                foreach (var order in relatedOrders)
                {
                    var orderItems = await _context.OrderItems.Where(oi => oi.OrderId == order.Id).ToListAsync();
                    _context.OrderItems.RemoveRange(orderItems);
                    _context.Orders.Remove(order);
                }
            }

            // Now we can safely delete the customer
            _dbSet.Remove(customer);
            await _context.SaveChangesAsync();
        }
    }
}