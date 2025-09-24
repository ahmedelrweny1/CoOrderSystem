using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CoOrderSystem.Core.DTOs.Requests;
using CoOrderSystem.Core.DTOs.Responses;
using CoOrderSystem.Core.Entities;
using CoOrderSystem.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace CoOrderSystem.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    // [Authorize] - Authentication disabled for development
    public class CustomersController : ControllerBase
    {
        private readonly ICustomerRepository _customerRepository;

        public CustomersController(ICustomerRepository customerRepository)
        {
            _customerRepository = customerRepository;
        }

        // GET: api/customers (with optional paging and filters)
        [HttpGet]
        [Authorize(Roles = "Admin,CallCenter,Inventory,Accountant")]
        public async Task<ActionResult<IEnumerable<CustomerDto>>> GetCustomers(
            [FromQuery] int? PageNumber,
            [FromQuery] int? PageSize,
            [FromQuery] string? SearchTerm,
            [FromQuery] bool? IsActive,
            [FromQuery] string? SortBy,
            [FromQuery] bool? SortDescending)
        {
            var customers = (await _customerRepository.GetAllAsync()).AsQueryable();

            if (!string.IsNullOrWhiteSpace(SearchTerm))
            {
                var term = SearchTerm.Trim().ToLower();
                customers = customers.Where(c => (c.FullName != null && c.FullName.ToLower().Contains(term))
                    || (c.Email != null && c.Email.ToLower().Contains(term))
                    || (c.Phone != null && c.Phone.ToLower().Contains(term)));
            }

            if (IsActive.HasValue)
            {
                customers = customers.Where(c => c.IsActive == IsActive.Value);
            }

            // Sorting (default by CreatedAt desc)
            bool desc = SortDescending ?? true;
            switch ((SortBy ?? string.Empty).ToLower())
            {
                case "name":
                    customers = desc ? customers.OrderByDescending(c => c.FullName) : customers.OrderBy(c => c.FullName);
                    break;
                case "email":
                    customers = desc ? customers.OrderByDescending(c => c.Email) : customers.OrderBy(c => c.Email);
                    break;
                default:
                    customers = desc ? customers.OrderByDescending(c => c.CreatedAt) : customers.OrderBy(c => c.CreatedAt);
                    break;
            }

            // Paging
            int page = Math.Max(1, PageNumber ?? 1);
            int size = Math.Clamp(PageSize ?? 10, 1, 200);
            var paged = customers.Skip((page - 1) * size).Take(size).ToList();

            var customerDtos = paged.Select(MapToCustomerDto).ToList();
            return Ok(customerDtos);
        }

        // GET: api/customers/5
        [HttpGet("{id}")]
        [Authorize(Roles = "Admin,CallCenter,Inventory,Accountant")]
        public async Task<ActionResult<CustomerDto>> GetCustomer(int id)
        {
            var customer = await _customerRepository.GetByIdAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            return MapToCustomerDto(customer);
        }

        // GET: api/customers/phone/{phone}
        [HttpGet("phone/{phone}")]
        [Authorize(Roles = "Admin,CallCenter,Inventory,Accountant")]
        public async Task<ActionResult<IEnumerable<CustomerDto>>> GetCustomerByPhone(string phone)
        {
            var normalized = NormalizePhone(phone);
            var matches = await _customerRepository.FindAsync(c => c.Phone == normalized || c.Phone == phone);
            var list = matches.Select(MapToCustomerDto).ToList();
            if (list.Count == 0) return NotFound();
            return Ok(list);
        }

        // GET: api/customers/search
        [HttpGet("search")]
        [Authorize(Roles = "Admin,CallCenter,Inventory,Accountant")]
        public async Task<ActionResult<IEnumerable<CustomerDto>>> SearchCustomers([FromQuery] string searchTerm, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            if (string.IsNullOrWhiteSpace(searchTerm)) return Ok(Array.Empty<CustomerDto>());
            var term = searchTerm.Trim().ToLower();
            var customers = (await _customerRepository.GetAllAsync())
                .Where(c => (c.FullName != null && c.FullName.ToLower().Contains(term))
                    || (c.Email != null && c.Email.ToLower().Contains(term))
                    || (c.Phone != null && c.Phone.ToLower().Contains(term)))
                .Skip(Math.Max(0, (pageNumber - 1) * pageSize))
                .Take(Math.Clamp(pageSize, 1, 200))
                .Select(MapToCustomerDto)
                .ToList();
            return Ok(customers);
        }

        // GET: api/customers/active
        [HttpGet("active")]
        [Authorize(Roles = "Admin,CallCenter,Inventory,Accountant")]
        public async Task<ActionResult<IEnumerable<CustomerDto>>> GetActiveCustomers([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            var customers = (await _customerRepository.GetAllAsync())
                .Where(c => c.IsActive)
                .OrderByDescending(c => c.CreatedAt)
                .Skip(Math.Max(0, (pageNumber - 1) * pageSize))
                .Take(Math.Clamp(pageSize, 1, 200))
                .Select(MapToCustomerDto)
                .ToList();
            return Ok(customers);
        }

        // POST: api/customers
        [HttpPost]
        [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [Authorize(Roles = "Admin,CallCenter")]
        public async Task<ActionResult<CustomerDto>> CreateCustomer(CustomerCreateDto customerCreateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var normalizedPhone = NormalizePhone(customerCreateDto.Phone);
            var existing = await _customerRepository.FindAsync(c => c.Phone == normalizedPhone);
            if (existing.Any())
            {
                return Conflict("Customer with this phone already exists");
            }

            var customer = new Customer
            {
                FullName = customerCreateDto.FullName,
                Email = customerCreateDto.Email,
                Phone = normalizedPhone,
                Street = customerCreateDto.Street,
                City = customerCreateDto.City,
                State = customerCreateDto.State,
                PostalCode = customerCreateDto.PostalCode,
                Country = customerCreateDto.Country ?? "Saudi Arabia",
                IsActive = true,
                CreatedBy = User.Identity?.Name ?? "system"
            };

            await _customerRepository.AddAsync(customer);

            return CreatedAtAction(nameof(GetCustomer), new { id = customer.Id }, MapToCustomerDto(customer));
        }

        // PUT: api/customers/5
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin,CallCenter")]
        public async Task<ActionResult<CustomerDto>> UpdateCustomer(int id, CustomerUpdateDto customerUpdateDto)
        {
            if (id != customerUpdateDto.Id)
            {
                return BadRequest("ID in the URL does not match the ID in the request body");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var customer = await _customerRepository.GetByIdAsync(id);
            if (customer == null)
            {
                return NotFound();
            }

            // Manual mapping
            customer.FullName = customerUpdateDto.FullName;
            customer.Email = customerUpdateDto.Email;
            var normalizedPhone = NormalizePhone(customerUpdateDto.Phone);
            // Check uniqueness against other customers
            var existingWithPhone = (await _customerRepository.FindAsync(c => c.Phone == normalizedPhone && c.Id != id)).Any();
            if (existingWithPhone)
            {
                return Conflict("Another customer with this phone already exists");
            }
            customer.Phone = normalizedPhone;
            customer.Street = customerUpdateDto.Street;
            customer.City = customerUpdateDto.City;
            customer.State = customerUpdateDto.State;
            customer.PostalCode = customerUpdateDto.PostalCode;
            customer.Country = customerUpdateDto.Country ?? "Saudi Arabia";
            customer.UpdatedAt = System.DateTime.UtcNow;
            customer.UpdatedBy = User.Identity?.Name ?? "system";

            await _customerRepository.UpdateAsync(customer);

            return Ok(MapToCustomerDto(customer));
        }

        // DELETE: api/customers/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteCustomer(int id)
        {
            var customer = await _customerRepository.GetByIdAsync(id);
            if (customer == null)
            {
                return NotFound();
            }

            await _customerRepository.DeleteAsync(id);

            return NoContent();
        }

        // Manual mapping helper
        private CustomerDto MapToCustomerDto(Customer customer)
        {
            return new CustomerDto
            {
                Id = customer.Id,
                FullName = customer.FullName,
                Email = customer.Email ?? string.Empty,
                Phone = customer.Phone,
                Address = $"{customer.Street}, {customer.City}, {customer.State} {customer.PostalCode}, {customer.Country}",
                Street = customer.Street,
                City = customer.City,
                State = customer.State,
                PostalCode = customer.PostalCode,
                Country = customer.Country,
                IsActive = customer.IsActive,
                CreatedAt = customer.CreatedAt,
                UpdatedAt = customer.UpdatedAt
            };
        }

        private static string NormalizePhone(string phone)
        {
            var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
            if (string.IsNullOrEmpty(digits)) return phone ?? string.Empty;
            if ((phone ?? string.Empty).StartsWith("+")) return phone;
            if (digits.StartsWith("966")) return "+" + digits;
            if (digits.StartsWith("20")) return "+" + digits;
            if (digits.StartsWith("05")) return "+966" + digits.TrimStart('0');
            if (digits.StartsWith("5")) return "+966" + digits;
            if (digits.StartsWith("01")) return "+20" + digits.TrimStart('0');
            return "+" + digits;
        }
    }
}