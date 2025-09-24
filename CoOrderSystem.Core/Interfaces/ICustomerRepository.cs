using System.Threading.Tasks;
using CoOrderSystem.Core.Entities;

namespace CoOrderSystem.Core.Interfaces
{
    public interface ICustomerRepository : IRepository<Customer>
    {
        Task<Customer> GetByEmailAsync(string email);
    }
}