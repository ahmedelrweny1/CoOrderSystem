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
    [AllowAnonymous]
    public class InventoryController : ControllerBase
    {
        private readonly IInventoryRepository _inventoryRepository;
        private readonly IProductRepository _productRepository;
        private readonly IWarehouseRepository _warehouseRepository;

        public InventoryController(
            IInventoryRepository inventoryRepository,
            IProductRepository productRepository,
            IWarehouseRepository warehouseRepository)
        {
            _inventoryRepository = inventoryRepository;
            _productRepository = productRepository;
            _warehouseRepository = warehouseRepository;
        }

        // GET: api/inventory
        [HttpGet]
        public async Task<ActionResult<IEnumerable<InventoryDto>>> GetInventory()
        {
            var inventories = await _inventoryRepository.GetAllAsync();
            var inventoryDtos = new List<InventoryDto>();

            foreach (var inventory in inventories)
            {
                inventoryDtos.Add(await MapToInventoryDtoAsync(inventory));
            }

            return Ok(inventoryDtos);
        }

        // GET: api/inventory/5
        [HttpGet("{id}")]
        public async Task<ActionResult<InventoryDto>> GetInventory(int id)
        {
            var inventory = await _inventoryRepository.GetByIdAsync(id);

            if (inventory == null)
            {
                return NotFound();
            }

            return await MapToInventoryDtoAsync(inventory);
        }

        // GET: api/inventory/product/5
        [HttpGet("product/{productId}")]
        public async Task<ActionResult<IEnumerable<InventoryDto>>> GetInventoryByProduct(int productId)
        {
            var product = await _productRepository.GetByIdAsync(productId);
            if (product == null)
            {
                return NotFound("Product not found");
            }

            var inventories = await _inventoryRepository.GetByProductAsync(productId);
            var inventoryDtos = new List<InventoryDto>();

            foreach (var inventory in inventories)
            {
                inventoryDtos.Add(await MapToInventoryDtoAsync(inventory));
            }

            return Ok(inventoryDtos);
        }

        // GET: api/inventory/warehouse/5
        [HttpGet("warehouse/{warehouseId}")]
        public async Task<ActionResult<IEnumerable<InventoryDto>>> GetInventoryByWarehouse(int warehouseId)
        {
            var warehouse = await _warehouseRepository.GetByIdAsync(warehouseId);
            if (warehouse == null)
            {
                return NotFound("Warehouse not found");
            }

            var inventories = await _inventoryRepository.GetByWarehouseAsync(warehouseId);
            var inventoryDtos = new List<InventoryDto>();

            foreach (var inventory in inventories)
            {
                inventoryDtos.Add(await MapToInventoryDtoAsync(inventory));
            }

            return Ok(inventoryDtos);
        }

        // GET: api/inventory/lowstock
        [HttpGet("lowstock")]
        public async Task<ActionResult<IEnumerable<InventoryDto>>> GetLowStockInventory()
        {
            var inventories = await _inventoryRepository.GetLowStockAsync();
            var inventoryDtos = new List<InventoryDto>();

            foreach (var inventory in inventories)
            {
                inventoryDtos.Add(await MapToInventoryDtoAsync(inventory));
            }

            return Ok(inventoryDtos);
        }

        // POST: api/inventory
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(InventoryDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<InventoryDto>> CreateInventory(InventoryCreateDto inventoryCreateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Verify product exists
            var product = await _productRepository.GetByIdAsync(inventoryCreateDto.ProductId);
            if (product == null)
            {
                ModelState.AddModelError("ProductId", "Product not found");
                return BadRequest(ModelState);
            }

            // Verify warehouse exists
            var warehouse = await _warehouseRepository.GetByIdAsync(inventoryCreateDto.WarehouseId);
            if (warehouse == null)
            {
                ModelState.AddModelError("WarehouseId", "Warehouse not found");
                return BadRequest(ModelState);
            }

            // Check if inventory already exists for this product and warehouse
            var existingInventory = await _inventoryRepository.GetByProductAndWarehouseAsync(
                inventoryCreateDto.ProductId, inventoryCreateDto.WarehouseId);

            if (existingInventory != null)
            {
                return BadRequest("Inventory already exists for this product in this warehouse. Use update instead.");
            }

            // Create new inventory record
            var inventory = new Inventory
            {
                ProductId = inventoryCreateDto.ProductId,
                WarehouseId = inventoryCreateDto.WarehouseId,
                Quantity = inventoryCreateDto.Quantity,
                ReorderLevel = inventoryCreateDto.ReorderLevel,
                Location = inventoryCreateDto.Location,
                IsActive = inventoryCreateDto.IsActive,
                CreatedBy = User.Identity?.Name
            };

            await _inventoryRepository.AddAsync(inventory);

            // Update product reorder flag if needed
            if (inventory.Quantity <= inventory.ReorderLevel)
            {
                product.NeedsReorder = true;
                await _productRepository.UpdateAsync(product);
            }

            return CreatedAtAction(nameof(GetInventory), new { id = inventory.Id }, 
                await MapToInventoryDtoAsync(inventory));
        }

        // PUT: api/inventory/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(InventoryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<InventoryDto>> UpdateInventory(int id, InventoryCreateDto inventoryUpdateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var inventory = await _inventoryRepository.GetByIdAsync(id);
            if (inventory == null)
            {
                return NotFound();
            }

            // Can't change product or warehouse for an existing inventory record
            if (inventory.ProductId != inventoryUpdateDto.ProductId || inventory.WarehouseId != inventoryUpdateDto.WarehouseId)
            {
                return BadRequest("Cannot change product or warehouse for existing inventory. Create a new inventory record instead.");
            }

            // Update inventory record
            inventory.Quantity = inventoryUpdateDto.Quantity;
            inventory.ReorderLevel = inventoryUpdateDto.ReorderLevel;
            inventory.Location = inventoryUpdateDto.Location;
            inventory.IsActive = inventoryUpdateDto.IsActive;
            inventory.UpdatedAt = System.DateTime.UtcNow;
            inventory.UpdatedBy = User.Identity?.Name;

            await _inventoryRepository.UpdateAsync(inventory);

            // Update product reorder flag if needed
            var product = await _productRepository.GetByIdAsync(inventory.ProductId);
            if (product != null)
            {
                bool needsReorder = inventory.Quantity <= inventory.ReorderLevel;
                if (product.NeedsReorder != needsReorder)
                {
                    product.NeedsReorder = needsReorder;
                    await _productRepository.UpdateAsync(product);
                }
            }

            return Ok(await MapToInventoryDtoAsync(inventory));
        }

        // Helper method to map Inventory to InventoryDto
        private async Task<InventoryDto> MapToInventoryDtoAsync(Inventory inventory)
        {
            var product = await _productRepository.GetByIdAsync(inventory.ProductId);
            var warehouse = await _warehouseRepository.GetByIdAsync(inventory.WarehouseId);

            return new InventoryDto
            {
                Id = inventory.Id,
                ProductId = inventory.ProductId,
                ProductName = product?.Name ?? "Unknown Product",
                ProductSKU = product?.SKU ?? "Unknown SKU",
                WarehouseId = inventory.WarehouseId,
                WarehouseName = warehouse?.Name ?? "Unknown Warehouse",
                Quantity = inventory.Quantity,
                ReorderLevel = inventory.ReorderLevel,
                Location = inventory.Location,
                IsActive = inventory.IsActive,
                IsLowStock = inventory.Quantity <= inventory.ReorderLevel,
                CreatedAt = inventory.CreatedAt,
                UpdatedAt = inventory.UpdatedAt
            };
        }
    }
}
