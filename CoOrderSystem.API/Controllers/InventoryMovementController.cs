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
    public class InventoryMovementController : ControllerBase
    {
        private readonly IInventoryMovementRepository _movementRepository;
        private readonly IProductRepository _productRepository;
        private readonly IWarehouseRepository _warehouseRepository;
        private readonly IOrderRepository _orderRepository;

        public InventoryMovementController(
            IInventoryMovementRepository movementRepository,
            IProductRepository productRepository,
            IWarehouseRepository warehouseRepository,
            IOrderRepository orderRepository)
        {
            _movementRepository = movementRepository;
            _productRepository = productRepository;
            _warehouseRepository = warehouseRepository;
            _orderRepository = orderRepository;
        }

        // GET: api/inventorymovement
        [HttpGet]
        public async Task<ActionResult<IEnumerable<InventoryMovementDto>>> GetInventoryMovements()
        {
            var movements = await _movementRepository.GetAllAsync();
            var movementDtos = new List<InventoryMovementDto>();

            foreach (var movement in movements)
            {
                movementDtos.Add(await MapToInventoryMovementDtoAsync(movement));
            }

            return Ok(movementDtos);
        }

        // GET: api/inventorymovement/5
        [HttpGet("{id}")]
        public async Task<ActionResult<InventoryMovementDto>> GetInventoryMovement(int id)
        {
            var movement = await _movementRepository.GetByIdAsync(id);

            if (movement == null)
            {
                return NotFound();
            }

            return await MapToInventoryMovementDtoAsync(movement);
        }

        // GET: api/inventorymovement/product/5
        [HttpGet("product/{productId}")]
        public async Task<ActionResult<IEnumerable<InventoryMovementDto>>> GetMovementsByProduct(int productId)
        {
            var product = await _productRepository.GetByIdAsync(productId);
            if (product == null)
            {
                return NotFound("Product not found");
            }

            var movements = await _movementRepository.GetByProductAsync(productId);
            var movementDtos = new List<InventoryMovementDto>();

            foreach (var movement in movements)
            {
                movementDtos.Add(await MapToInventoryMovementDtoAsync(movement));
            }

            return Ok(movementDtos);
        }

        // GET: api/inventorymovement/warehouse/5
        [HttpGet("warehouse/{warehouseId}")]
        public async Task<ActionResult<IEnumerable<InventoryMovementDto>>> GetMovementsByWarehouse(int warehouseId)
        {
            var warehouse = await _warehouseRepository.GetByIdAsync(warehouseId);
            if (warehouse == null)
            {
                return NotFound("Warehouse not found");
            }

            var movements = await _movementRepository.GetByWarehouseAsync(warehouseId);
            var movementDtos = new List<InventoryMovementDto>();

            foreach (var movement in movements)
            {
                movementDtos.Add(await MapToInventoryMovementDtoAsync(movement));
            }

            return Ok(movementDtos);
        }

        // GET: api/inventorymovement/order/5
        [HttpGet("order/{orderId}")]
        public async Task<ActionResult<IEnumerable<InventoryMovementDto>>> GetMovementsByOrder(int orderId)
        {
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null)
            {
                return NotFound("Order not found");
            }

            var movements = await _movementRepository.GetByOrderAsync(orderId);
            var movementDtos = new List<InventoryMovementDto>();

            foreach (var movement in movements)
            {
                movementDtos.Add(await MapToInventoryMovementDtoAsync(movement));
            }

            return Ok(movementDtos);
        }

        // POST: api/inventorymovement
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(InventoryMovementDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<InventoryMovementDto>> CreateInventoryMovement(InventoryMovementCreateDto movementDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Verify product exists
            var product = await _productRepository.GetByIdAsync(movementDto.ProductId);
            if (product == null)
            {
                ModelState.AddModelError("ProductId", "Product not found");
                return BadRequest(ModelState);
            }

            // Verify warehouse exists
            var warehouse = await _warehouseRepository.GetByIdAsync(movementDto.WarehouseId);
            if (warehouse == null)
            {
                ModelState.AddModelError("WarehouseId", "Warehouse not found");
                return BadRequest(ModelState);
            }

            // Verify destination warehouse exists if specified
            if (movementDto.DestinationWarehouseId.HasValue)
            {
                var destWarehouse = await _warehouseRepository.GetByIdAsync(movementDto.DestinationWarehouseId.Value);
                if (destWarehouse == null)
                {
                    ModelState.AddModelError("DestinationWarehouseId", "Destination warehouse not found");
                    return BadRequest(ModelState);
                }
            }

            // Verify order exists if specified
            if (movementDto.OrderId.HasValue)
            {
                var order = await _orderRepository.GetByIdAsync(movementDto.OrderId.Value);
                if (order == null)
                {
                    ModelState.AddModelError("OrderId", "Order not found");
                    return BadRequest(ModelState);
                }
            }

            // Create the inventory movement
            var movement = new InventoryMovement
            {
                ProductId = movementDto.ProductId,
                WarehouseId = movementDto.WarehouseId,
                DestinationWarehouseId = movementDto.DestinationWarehouseId,
                MovementType = movementDto.MovementType,
                Quantity = movementDto.Quantity,
                Reason = movementDto.Reason,
                OrderId = movementDto.OrderId,
                ReferenceNumber = movementDto.ReferenceNumber,
                MovementDate = System.DateTime.UtcNow,
                CreatedBy = User.Identity?.Name
            };

            // Record the movement and update inventory quantities
            var createdMovement = await _movementRepository.RecordMovementAsync(movement);

            return CreatedAtAction(nameof(GetInventoryMovement), new { id = createdMovement.Id }, 
                await MapToInventoryMovementDtoAsync(createdMovement));
        }

        // Helper method to map InventoryMovement to InventoryMovementDto
        private async Task<InventoryMovementDto> MapToInventoryMovementDtoAsync(InventoryMovement movement)
        {
            var product = await _productRepository.GetByIdAsync(movement.ProductId);
            var warehouse = await _warehouseRepository.GetByIdAsync(movement.WarehouseId);
            
            Warehouse destinationWarehouse = null;
            if (movement.DestinationWarehouseId.HasValue)
            {
                destinationWarehouse = await _warehouseRepository.GetByIdAsync(movement.DestinationWarehouseId.Value);
            }

            return new InventoryMovementDto
            {
                Id = movement.Id,
                ProductId = movement.ProductId,
                ProductName = product?.Name ?? "Unknown Product",
                ProductSKU = product?.SKU ?? "Unknown SKU",
                WarehouseId = movement.WarehouseId,
                WarehouseName = warehouse?.Name ?? "Unknown Warehouse",
                DestinationWarehouseId = movement.DestinationWarehouseId,
                DestinationWarehouseName = destinationWarehouse?.Name,
                MovementTypeName = movement.MovementType.ToString(),
                Quantity = movement.Quantity,
                Reason = movement.Reason,
                OrderId = movement.OrderId,
                ReferenceNumber = movement.ReferenceNumber,
                MovementDate = movement.MovementDate,
                CreatedBy = movement.CreatedBy,
                CreatedAt = movement.CreatedAt
            };
        }
    }
}
