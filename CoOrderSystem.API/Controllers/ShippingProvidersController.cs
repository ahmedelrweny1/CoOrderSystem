using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CoOrderSystem.Core.DTOs.Requests;
using CoOrderSystem.Core.DTOs.Responses;
using CoOrderSystem.Core.Entities;
using CoOrderSystem.Core.Interfaces;

namespace CoOrderSystem.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    //[Authorize]
    public class ShippingProvidersController : ControllerBase
    {
        private readonly IShippingProviderRepository _shippingProviderRepository;

        public ShippingProvidersController(IShippingProviderRepository shippingProviderRepository)
        {
            _shippingProviderRepository = shippingProviderRepository;
        }

        // GET: api/shippingproviders
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ShippingProviderDto>>> GetShippingProviders()
        {
            var providers = await _shippingProviderRepository.GetAllAsync();
            var providerDtos = new List<ShippingProviderDto>();

            foreach (var provider in providers)
            {
                providerDtos.Add(MapToShippingProviderDto(provider));
            }

            return Ok(providerDtos);
        }

        // GET: api/shippingproviders/active
        [HttpGet("active")]
        public async Task<ActionResult<IEnumerable<ShippingProviderDto>>> GetActiveShippingProviders()
        {
            var providers = await _shippingProviderRepository.GetActiveProvidersAsync();
            var providerDtos = new List<ShippingProviderDto>();

            foreach (var provider in providers)
            {
                providerDtos.Add(MapToShippingProviderDto(provider));
            }

            return Ok(providerDtos);
        }

        // GET: api/shippingproviders/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ShippingProviderDto>> GetShippingProvider(int id)
        {
            var provider = await _shippingProviderRepository.GetByIdAsync(id);

            if (provider == null)
            {
                return NotFound();
            }

            return MapToShippingProviderDto(provider);
        }

        // POST: api/shippingproviders
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(ShippingProviderDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ShippingProviderDto>> CreateShippingProvider(ShippingProviderCreateDto providerCreateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var provider = new ShippingProvider
            {
                Name = providerCreateDto.Name,
                Description = providerCreateDto.Description,
                ApiEndpoint = providerCreateDto.ApiEndpoint,
                ApiKey = providerCreateDto.ApiKey,
                AccountNumber = providerCreateDto.AccountNumber,
                Phone = providerCreateDto.Phone,
                Email = providerCreateDto.Email,
                WebsiteUrl = providerCreateDto.WebsiteUrl,
                TrackingUrlTemplate = providerCreateDto.TrackingUrlTemplate,
                BaseFee = providerCreateDto.BaseFee,
                RatePerKg = providerCreateDto.RatePerKg,
                IsActive = providerCreateDto.IsActive,
                CreatedBy = User.Identity?.Name
            };

            await _shippingProviderRepository.AddAsync(provider);

            return CreatedAtAction(nameof(GetShippingProvider), new { id = provider.Id }, MapToShippingProviderDto(provider));
        }

        // PUT: api/shippingproviders/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(ShippingProviderDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ShippingProviderDto>> UpdateShippingProvider(int id, ShippingProviderCreateDto providerUpdateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var provider = await _shippingProviderRepository.GetByIdAsync(id);

            if (provider == null)
            {
                return NotFound();
            }

            // Update provider properties
            provider.Name = providerUpdateDto.Name;
            provider.Description = providerUpdateDto.Description;
            provider.ApiEndpoint = providerUpdateDto.ApiEndpoint;
            provider.ApiKey = providerUpdateDto.ApiKey;
            provider.AccountNumber = providerUpdateDto.AccountNumber;
            provider.Phone = providerUpdateDto.Phone;
            provider.Email = providerUpdateDto.Email;
            provider.WebsiteUrl = providerUpdateDto.WebsiteUrl;
            provider.TrackingUrlTemplate = providerUpdateDto.TrackingUrlTemplate;
            provider.BaseFee = providerUpdateDto.BaseFee;
            provider.RatePerKg = providerUpdateDto.RatePerKg;
            provider.IsActive = providerUpdateDto.IsActive;
            provider.UpdatedAt = System.DateTime.UtcNow;
            provider.UpdatedBy = User.Identity?.Name;

            await _shippingProviderRepository.UpdateAsync(provider);

            return Ok(MapToShippingProviderDto(provider));
        }

        // DELETE: api/shippingproviders/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteShippingProvider(int id)
        {
            var provider = await _shippingProviderRepository.GetByIdAsync(id);

            if (provider == null)
            {
                return NotFound();
            }

            // Soft delete by setting IsActive to false
            provider.IsActive = false;
            provider.UpdatedAt = System.DateTime.UtcNow;
            provider.UpdatedBy = User.Identity?.Name;

            await _shippingProviderRepository.UpdateAsync(provider);

            return NoContent();
        }

        // Mapping helper
        private ShippingProviderDto MapToShippingProviderDto(ShippingProvider provider)
        {
            return new ShippingProviderDto
            {
                Id = provider.Id,
                Name = provider.Name,
                Description = provider.Description ?? string.Empty,
                WebsiteUrl = provider.WebsiteUrl ?? string.Empty,
                Phone = provider.Phone ?? string.Empty,
                Email = provider.Email ?? string.Empty,
                TrackingUrlTemplate = provider.TrackingUrlTemplate ?? string.Empty,
                BaseFee = provider.BaseFee,
                RatePerKg = provider.RatePerKg,
                IsActive = provider.IsActive,
                CreatedAt = provider.CreatedAt,
                UpdatedAt = provider.UpdatedAt
            };
        }
    }
}
