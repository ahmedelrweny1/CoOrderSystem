using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using CoOrderSystem.Core.DTOs.Requests;
using CoOrderSystem.Core.DTOs.Responses;
using CoOrderSystem.Core.Entities;
using CoOrderSystem.Core.Interfaces;

namespace CoOrderSystem.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    // [Authorize] - Authentication disabled for development
    public class ProductsController : ControllerBase
    {
        private readonly IProductRepository _productRepository;

        public ProductsController(IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }

        // GET: api/products (with optional filters)
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<ProductDto>>> GetProducts(
            [FromQuery] int? Page,
            [FromQuery] int? Size,
            [FromQuery] string? Category,
            [FromQuery] string? Search,
            [FromQuery] decimal? MinPrice,
            [FromQuery] decimal? MaxPrice,
            [FromQuery] bool? InStock)
        {
            var products = (await _productRepository.GetAllAsync()).AsQueryable();

            if (!string.IsNullOrWhiteSpace(Search))
            {
                var term = Search.Trim().ToLower();
                products = products.Where(p => (p.Name != null && p.Name.ToLower().Contains(term))
                    || (p.Description != null && p.Description.ToLower().Contains(term))
                    || (p.SKU != null && p.SKU.ToLower().Contains(term)));
            }
            if (MinPrice.HasValue) products = products.Where(p => p.BasePrice >= MinPrice.Value);
            if (MaxPrice.HasValue) products = products.Where(p => p.BasePrice <= MaxPrice.Value);
            // Category not implemented on entity; ignore for now
            if (InStock.HasValue)
            {
                // Simple proxy: treat active as in-stock for now
                products = products.Where(p => p.IsActive == InStock.Value || p.IsActive);
            }

            products = products.OrderByDescending(p => p.CreatedAt);

            int page = Math.Max(1, Page ?? 1);
            int size = Math.Clamp(Size ?? 10, 1, 200);
            var result = products.Skip((page - 1) * size).Take(size).Select(MapToProductDto).ToList();
            return Ok(result);
        }

        // GET: api/products/5
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<ProductDto>> GetProduct(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);

            if (product == null)
            {
                return NotFound();
            }

            return MapToProductDto(product);
        }

        // GET: api/products/available
        [HttpGet("available")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<ProductDto>>> GetAvailableProducts()
        {
            var products = await _productRepository.GetAvailableProductsAsync();
            var productDtos = new List<ProductDto>();

            foreach (var product in products)
            {
                productDtos.Add(MapToProductDto(product));
            }

            return Ok(productDtos);
        }

        // POST: api/products
        [HttpPost]
        [Authorize(Roles = "Admin,Accountant")]
        [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ProductDto>> CreateProduct(ProductCreateDto productCreateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var product = new Product
            {
                Name = productCreateDto.Name,
                Description = productCreateDto.Description,
                BasePrice = productCreateDto.Price,
                CostPrice = productCreateDto.CostPrice,
                SKU = productCreateDto.SKU,
                IsActive = productCreateDto.IsActive,
                Currency = "SAR",
                CreatedBy = User.Identity?.Name ?? "system"
            };

            await _productRepository.AddAsync(product);

            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, MapToProductDto(product));
        }

        // PUT: api/products/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Accountant")]
        [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductDto>> UpdateProduct(int id, ProductUpdateDto productUpdateDto)
        {
            if (id != productUpdateDto.Id)
            {
                return BadRequest("ID in the URL does not match the ID in the request body");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            // Manual mapping
            product.Name = productUpdateDto.Name;
            product.Description = productUpdateDto.Description;
            product.BasePrice = productUpdateDto.Price;
            product.SKU = productUpdateDto.SKU;
            product.IsActive = productUpdateDto.IsActive;
            product.UpdatedAt = System.DateTime.UtcNow;
            product.UpdatedBy = User.Identity?.Name ?? "system";

            await _productRepository.UpdateAsync(product);

            return Ok(MapToProductDto(product));
        }

        // DELETE: api/products/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Accountant")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            await _productRepository.DeleteAsync(id);

            return NoContent();
        }

        // Manual mapping helper
        private ProductDto MapToProductDto(Product product)
        {
            return new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description ?? string.Empty,
                Price = product.BasePrice,
                StockQuantity = 0, // Get from inventory if needed
                SKU = product.SKU,
                IsAvailable = product.IsActive,
                CreatedAt = product.CreatedAt,
                UpdatedAt = product.UpdatedAt
            };
        }
    }
}