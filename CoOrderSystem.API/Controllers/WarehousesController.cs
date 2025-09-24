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
    public class WarehousesController : ControllerBase
    {
        private readonly IWarehouseRepository _warehouseRepository;

        public WarehousesController(IWarehouseRepository warehouseRepository)
        {
            _warehouseRepository = warehouseRepository;
        }

        // GET: api/warehouses
        [HttpGet]
        public async Task<ActionResult<IEnumerable<WarehouseDto>>> GetWarehouses()
        {
            var warehouses = await _warehouseRepository.GetAllAsync();
            var warehouseDtos = new List<WarehouseDto>();

            foreach (var warehouse in warehouses)
            {
                warehouseDtos.Add(MapToWarehouseDto(warehouse));
            }

            return Ok(warehouseDtos);
        }

        // GET: api/warehouses/active
        [HttpGet("active")]
        public async Task<ActionResult<IEnumerable<WarehouseDto>>> GetActiveWarehouses()
        {
            var warehouses = await _warehouseRepository.GetActiveWarehousesAsync();
            var warehouseDtos = new List<WarehouseDto>();

            foreach (var warehouse in warehouses)
            {
                warehouseDtos.Add(MapToWarehouseDto(warehouse));
            }

            return Ok(warehouseDtos);
        }

        // GET: api/warehouses/5
        [HttpGet("{id}")]
        public async Task<ActionResult<WarehouseDto>> GetWarehouse(int id)
        {
            var warehouse = await _warehouseRepository.GetByIdAsync(id);

            if (warehouse == null)
            {
                return NotFound();
            }

            return MapToWarehouseDto(warehouse);
        }

        // POST: api/warehouses
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(WarehouseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<WarehouseDto>> CreateWarehouse(WarehouseCreateDto warehouseCreateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var warehouse = new Warehouse
            {
                Name = warehouseCreateDto.Name,
                Address = warehouseCreateDto.Address,
                City = warehouseCreateDto.City,
                State = warehouseCreateDto.State,
                PostalCode = warehouseCreateDto.PostalCode,
                Country = warehouseCreateDto.Country,
                Phone = warehouseCreateDto.Phone,
                Email = warehouseCreateDto.Email,
                IsActive = warehouseCreateDto.IsActive,
                CreatedBy = User.Identity?.Name
            };

            await _warehouseRepository.AddAsync(warehouse);

            return CreatedAtAction(nameof(GetWarehouse), new { id = warehouse.Id }, MapToWarehouseDto(warehouse));
        }

        // PUT: api/warehouses/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(WarehouseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<WarehouseDto>> UpdateWarehouse(int id, WarehouseCreateDto warehouseUpdateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var warehouse = await _warehouseRepository.GetByIdAsync(id);

            if (warehouse == null)
            {
                return NotFound();
            }

            // Update warehouse properties
            warehouse.Name = warehouseUpdateDto.Name;
            warehouse.Address = warehouseUpdateDto.Address;
            warehouse.City = warehouseUpdateDto.City;
            warehouse.State = warehouseUpdateDto.State;
            warehouse.PostalCode = warehouseUpdateDto.PostalCode;
            warehouse.Country = warehouseUpdateDto.Country;
            warehouse.Phone = warehouseUpdateDto.Phone;
            warehouse.Email = warehouseUpdateDto.Email;
            warehouse.IsActive = warehouseUpdateDto.IsActive;
            warehouse.UpdatedAt = System.DateTime.UtcNow;
            warehouse.UpdatedBy = User.Identity?.Name;

            await _warehouseRepository.UpdateAsync(warehouse);

            return Ok(MapToWarehouseDto(warehouse));
        }

        // DELETE: api/warehouses/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteWarehouse(int id)
        {
            var warehouse = await _warehouseRepository.GetByIdAsync(id);

            if (warehouse == null)
            {
                return NotFound();
            }

            // Soft delete by setting IsActive to false
            warehouse.IsActive = false;
            warehouse.UpdatedAt = System.DateTime.UtcNow;
            warehouse.UpdatedBy = User.Identity?.Name;

            await _warehouseRepository.UpdateAsync(warehouse);

            return NoContent();
        }

        // Mapping helper
        private WarehouseDto MapToWarehouseDto(Warehouse warehouse)
        {
            return new WarehouseDto
            {
                Id = warehouse.Id,
                Name = warehouse.Name,
                Address = warehouse.Address,
                City = warehouse.City,
                State = warehouse.State,
                PostalCode = warehouse.PostalCode,
                Country = warehouse.Country,
                Phone = warehouse.Phone,
                Email = warehouse.Email,
                IsActive = warehouse.IsActive,
                CreatedAt = warehouse.CreatedAt,
                UpdatedAt = warehouse.UpdatedAt
            };
        }
    }
}
