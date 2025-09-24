using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using CoOrderSystem.Core.DTOs.Requests;
using CoOrderSystem.Core.DTOs.Responses;
using CoOrderSystem.Core.Entities;
using CoOrderSystem.Core.Enums;
using CoOrderSystem.Core.Interfaces;

namespace CoOrderSystem.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    // [Authorize] - Authentication disabled for development
    public class OrdersController : ControllerBase
    {
        private readonly IOrderRepository _orderRepository;
        private readonly ICustomerRepository _customerRepository;
        private readonly IProductRepository _productRepository;
        private readonly IShippingProviderRepository _shippingProviderRepository;
        private readonly IInventoryRepository _inventoryRepository;
        private readonly IInventoryMovementRepository _inventoryMovementRepository;

        public OrdersController(
            IOrderRepository orderRepository,
            ICustomerRepository customerRepository,
            IProductRepository productRepository,
            IShippingProviderRepository shippingProviderRepository,
            IInventoryRepository inventoryRepository,
            IInventoryMovementRepository inventoryMovementRepository)
        {
            _orderRepository = orderRepository;
            _customerRepository = customerRepository;
            _productRepository = productRepository;
            _shippingProviderRepository = shippingProviderRepository;
            _inventoryRepository = inventoryRepository;
            _inventoryMovementRepository = inventoryMovementRepository;
        }

        // GET: api/orders (with optional filters)
        [HttpGet]
        [Authorize(Roles = "Admin,CallCenter,Inventory,Accountant")]
        public async Task<ActionResult<IEnumerable<OrderDto>>> GetOrders(
            [FromQuery] int? PageNumber,
            [FromQuery] int? PageSize,
            [FromQuery] string? Status,
            [FromQuery] DateTime? FromDate,
            [FromQuery] DateTime? ToDate,
            [FromQuery] int? CustomerId)
        {
            var orders = (await _orderRepository.GetAllAsync()).AsQueryable();

            if (!string.IsNullOrWhiteSpace(Status) && Enum.TryParse<OrderStatus>(Status, true, out var st))
            {
                orders = orders.Where(o => o.Status == st);
            }
            if (FromDate.HasValue) orders = orders.Where(o => o.OrderDate >= FromDate.Value);
            if (ToDate.HasValue) orders = orders.Where(o => o.OrderDate <= ToDate.Value);
            if (CustomerId.HasValue) orders = orders.Where(o => o.CustomerId == CustomerId.Value);

            orders = orders.OrderByDescending(o => o.CreatedAt);

            int page = Math.Max(1, PageNumber ?? 1);
            int size = Math.Clamp(PageSize ?? 10, 1, 200);
            
            var pageIds = orders.Skip((page - 1) * size).Take(size).Select(o => o.Id).ToList();
            var result = new List<OrderDto>();
            foreach (var id in pageIds)
            {
                var orderWithDetails = await _orderRepository.GetOrderWithItemsAsync(id);
                result.Add(MapToOrderDto(orderWithDetails));
            }
            return Ok(result);
        }

        // GET: api/orders/5
        [HttpGet("{id}")]
        [Authorize(Roles = "Admin,CallCenter,Inventory,Accountant")]
        public async Task<ActionResult<OrderDto>> GetOrder(int id)
        {
            var order = await _orderRepository.GetOrderWithItemsAsync(id);

            if (order == null)
            {
                return NotFound();
            }

            return MapToOrderDto(order);
        }

        // GET: api/orders/number/{orderNumber}
        [HttpGet("number/{orderNumber}")]
        [Authorize(Roles = "Admin,CallCenter,Inventory,Accountant")]
        public async Task<ActionResult<OrderDto>> GetOrderByNumber(string orderNumber)
        {
            var matches = await _orderRepository.FindAsync(o => o.OrderNumber == orderNumber);
            var order = matches.FirstOrDefault();
            if (order == null) return NotFound();
            var withItems = await _orderRepository.GetOrderWithItemsAsync(order.Id);
            return MapToOrderDto(withItems);
        }

        // GET: api/orders/customer/5
        [HttpGet("customer/{customerId}")]
        [Authorize(Roles = "Admin,CallCenter,Inventory,Accountant")]
        public async Task<ActionResult<IEnumerable<OrderDto>>> GetOrdersByCustomer(int customerId)
        {
            var customer = await _customerRepository.GetByIdAsync(customerId);
            if (customer == null)
            {
                return NotFound("Customer not found");
            }

            var orders = await _orderRepository.GetOrdersByCustomerAsync(customerId);
            var orderDtos = new List<OrderDto>();

            foreach (var order in orders)
            {
                var orderWithDetails = await _orderRepository.GetOrderWithItemsAsync(order.Id);
                orderDtos.Add(MapToOrderDto(orderWithDetails));
            }

            return Ok(orderDtos);
        }

        // GET: api/orders/external-system/{externalSystemId}
        [HttpGet("external-system/{externalSystemId}")]
        [Authorize(Roles = "Admin,CallCenter,Inventory,Accountant")]
        public async Task<ActionResult<IEnumerable<OrderDto>>> GetOrdersByExternalSystem(int externalSystemId)
        {
            var orders = await _orderRepository.GetOrdersByExternalSystemAsync(externalSystemId);
            var orderDtos = new List<OrderDto>();
            foreach (var o in orders)
            {
                // hydrate with items for consistent response
                var withItems = await _orderRepository.GetOrderWithItemsAsync(o.Id);
                orderDtos.Add(MapToOrderDto(withItems));
            }
            return Ok(orderDtos);
        }

        // POST: api/orders
        [HttpPost]
        [Authorize(Roles = "Admin,CallCenter")]
        [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<OrderDto>> CreateOrder(OrderCreateDto orderCreateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Verify customer exists
            var customer = await _customerRepository.GetByIdAsync(orderCreateDto.CustomerId);
            if (customer == null)
            {
                ModelState.AddModelError("CustomerId", "Customer not found");
                return BadRequest(ModelState);
            }

            // Verify shipping provider if specified
            ShippingProvider? shippingProvider = null;
            if (orderCreateDto.ShippingProviderId.HasValue)
            {
                shippingProvider = await _shippingProviderRepository.GetByIdAsync(orderCreateDto.ShippingProviderId.Value);
                if (shippingProvider == null)
                {
                    ModelState.AddModelError("ShippingProviderId", "Shipping provider not found");
                    return BadRequest(ModelState);
                }
            }

            // Create the order
            var order = new Order
            {
                OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmssfff}",
                CustomerId = orderCreateDto.CustomerId,
                OrderDate = DateTime.UtcNow,
                Status = OrderStatus.Pending,
                ShippingStreet = orderCreateDto.ShippingStreet ?? customer.Street,
                ShippingCity = orderCreateDto.ShippingCity ?? customer.City,
                ShippingState = orderCreateDto.ShippingState ?? customer.State,
                ShippingPostalCode = orderCreateDto.ShippingPostalCode ?? customer.PostalCode,
                ShippingCountry = orderCreateDto.ShippingCountry ?? customer.Country,
                PaymentMethod = orderCreateDto.PaymentMethod,
                PaymentStatus = orderCreateDto.PaymentMethod == PaymentMethod.COD ? PaymentStatus.COD : PaymentStatus.Pending,
                ShippingProviderId = orderCreateDto.ShippingProviderId,
                Currency = "SAR",
                SubTotal = 0,
                TaxAmount = 0,
                ShippingAmount = orderCreateDto.ShippingAmount,
                DiscountAmount = orderCreateDto.DiscountAmount,
                TotalAmount = 0, // Will calculate below
                Items = new List<OrderItem>(),
                CreatedBy = User.Identity?.Name ?? "system"
            };

            // Process order items with stock validation (simple check: quantity must be available in any warehouse)
            decimal subTotal = 0;
            foreach (var itemDto in orderCreateDto.OrderItems)
            {
                // Get product
                var product = await _productRepository.GetByIdAsync(itemDto.ProductId);
                if (product == null)
                {
                    ModelState.AddModelError($"OrderItems[{orderCreateDto.OrderItems.IndexOf(itemDto)}].ProductId", 
                        $"Product with ID {itemDto.ProductId} not found");
                    continue;
                }

                // Check if product is active
                if (product.IsActive == false)
                {
                    ModelState.AddModelError($"OrderItems[{orderCreateDto.OrderItems.IndexOf(itemDto)}].ProductId", 
                        $"Product {product.Name} is not active");
                    continue;
                }
                
                // Basic stock availability check (dev: ensure non-negative requested quantity)
                if (itemDto.Quantity <= 0)
                {
                    ModelState.AddModelError($"OrderItems[{orderCreateDto.OrderItems.IndexOf(itemDto)}].Quantity", "Quantity must be at least 1");
                    continue;
                }

                // Stock availability check across warehouses
                var inventoriesForProduct = await _inventoryRepository.GetByProductAsync(product.Id);
                var availableQty = inventoriesForProduct.Sum(i => i.Quantity);
                if (availableQty < itemDto.Quantity)
                {
                    ModelState.AddModelError($"OrderItems[{orderCreateDto.OrderItems.IndexOf(itemDto)}].Quantity", $"Insufficient stock for product {product.SKU}. Available: {availableQty}, requested: {itemDto.Quantity}");
                    continue;
                }

                // Create order item
                var orderItem = new OrderItem
                {
                    ProductId = product.Id,
                    ProductSku = product.SKU,
                    ProductName = product.Name,
                    Quantity = itemDto.Quantity,
                    UnitPrice = product.BasePrice,
                    Currency = product.Currency,
                    DiscountPercentage = itemDto.DiscountPercentage
                };
                
                // Calculate line total
                decimal lineTotal = itemDto.Quantity * product.BasePrice;
                if (itemDto.DiscountPercentage.HasValue && itemDto.DiscountPercentage.Value > 0)
                {
                    lineTotal = lineTotal * (1 - (itemDto.DiscountPercentage.Value / 100m));
                }
                
                orderItem.LineTotal = lineTotal;
                order.Items.Add(orderItem);
                
                // Add to subtotal
                subTotal += lineTotal;
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Calculate order totals
            order.SubTotal = subTotal;
            order.TotalAmount = CalculateOrderTotal(order);

            // Save the order
            await _orderRepository.AddAsync(order);

            // Now get the complete order with all relationships loaded
            var createdOrder = await _orderRepository.GetOrderWithItemsAsync(order.Id);
            return CreatedAtAction(nameof(GetOrder), new { id = createdOrder.Id }, MapToOrderDto(createdOrder));
        }

        // PUT: api/orders/5/status
        [HttpPut("{id}/status")]
        [Authorize(Roles = "Admin")] // restrict generic status changes to Admin; use specific endpoints below for roles
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        // [Authorize(Roles = "Admin")] - Authorization disabled for development
        public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] object statusPayload)
        {
            // Accept either raw string or { "status": "..." }
            string statusString = statusPayload?.ToString()?.Trim('"', '\'', ' ') ?? string.Empty;
            if (statusPayload is not string && statusPayload is not null)
            {
                try
                {
                    var dict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(statusPayload.ToString() ?? "{}");
                    if (dict != null && dict.TryGetValue("status", out var s)) statusString = s;
                }
                catch { }
            }

            var order = await _orderRepository.GetOrderWithItemsAsync(id);
            if (order == null)
            {
                return NotFound();
            }

            // Convert string status to enum
            if (Enum.TryParse<OrderStatus>(statusString, true, out var orderStatus))
            {
                // Prevent reverting from shipped/delivered/completed back to earlier states
                if ((order.Status == OrderStatus.Shipped || order.Status == OrderStatus.Delivered || order.Status == OrderStatus.Completed)
                    && (orderStatus == OrderStatus.Pending || orderStatus == OrderStatus.Confirmed))
                {
                    return BadRequest("Cannot revert order status after shipping.");
                }

                // Apply status and movement side effects
                order.Status = orderStatus;
                
                // Set relevant dates based on status
                if (orderStatus == OrderStatus.Shipped && !order.ShippedDate.HasValue)
                {
                    order.ShippedDate = DateTime.UtcNow;

                    // Create stock-out movements for each item on shipment
                    if (order.Items != null)
                    {
                        foreach (var item in order.Items)
                        {
                            // Pick a warehouse with available stock for this product
                            var inventories = await _inventoryRepository.GetByProductAsync(item.ProductId);
                            var selectedWarehouse = inventories.OrderByDescending(i => i.Quantity).FirstOrDefault();
                            var warehouseId = selectedWarehouse?.WarehouseId ?? 1;

                            var movement = new InventoryMovement
                            {
                                ProductId = item.ProductId,
                                WarehouseId = warehouseId,
                                MovementType = MovementType.StockOut,
                                Quantity = item.Quantity,
                                Reason = $"Order {order.Id} shipment",
                                OrderId = order.Id,
                                ReferenceNumber = $"ORD-{order.Id}",
                                MovementDate = DateTime.UtcNow,
                                CreatedAt = DateTime.UtcNow,
                                CreatedBy = User.Identity?.Name ?? "system"
                            };
                            await _inventoryMovementRepository.RecordMovementAsync(movement);
                        }
                    }
                }
                else if (orderStatus == OrderStatus.Delivered && !order.DeliveredDate.HasValue)
                {
                    order.DeliveredDate = DateTime.UtcNow;
                    
                    // If this is a COD order and it's delivered, mark payment as received
                    if (order.PaymentMethod == PaymentMethod.COD && order.PaymentStatus != PaymentStatus.Received)
                    {
                        order.PaymentStatus = PaymentStatus.Received;
                        order.PaymentReceivedDate = DateTime.UtcNow;
                        order.AmountReceived = order.TotalAmount;
                    }
                }
                else if (orderStatus == OrderStatus.Cancelled)
                {
                    // If cancellation occurs after shipment, restock items
                    if (order.ShippedDate.HasValue)
                    {
                        if (order.Items != null)
                        {
                            foreach (var item in order.Items)
                            {
                                var inventories = await _inventoryRepository.GetByProductAsync(item.ProductId);
                                var selectedWarehouse = inventories.OrderByDescending(i => i.Quantity).FirstOrDefault();
                                var warehouseId = selectedWarehouse?.WarehouseId ?? 1;

                                var movement = new InventoryMovement
                                {
                                    ProductId = item.ProductId,
                                    WarehouseId = warehouseId,
                                    MovementType = MovementType.Returned,
                                    Quantity = item.Quantity,
                                    Reason = $"Order {order.Id} cancellation after shipment",
                                    OrderId = order.Id,
                                    ReferenceNumber = $"ORD-{order.Id}",
                                    MovementDate = DateTime.UtcNow,
                                    CreatedAt = DateTime.UtcNow,
                                    CreatedBy = User.Identity?.Name ?? "system"
                                };
                                await _inventoryMovementRepository.RecordMovementAsync(movement);
                            }
                        }
                    }
                }
                
                order.UpdatedBy = User.Identity?.Name ?? "system";
                await _orderRepository.UpdateAsync(order);
                return NoContent();
            }
            
            return BadRequest("Invalid order status");
        }

        // Compatibility endpoints mapping to UpdateOrderStatus/UpdatePaymentStatus
        [HttpPut("{id}/confirm")]
        [Authorize(Roles = "Admin,CallCenter")]
        public Task<IActionResult> Confirm(int id, [FromBody] object body) => UpdateOrderStatus(id, "Confirmed");

        [HttpPut("{id}/ship")]
        [Authorize(Roles = "Admin,Inventory,Accountant")]
        public Task<IActionResult> Ship(int id, [FromBody] object body) => UpdateOrderStatus(id, "Shipped");

        [HttpPut("{id}/cancel")]
        [Authorize(Roles = "Admin,CallCenter,Accountant")]
        public Task<IActionResult> Cancel(int id, [FromBody] object body) => UpdateOrderStatus(id, "Cancelled");

        [HttpPut("{id}/delay")]
        [Authorize(Roles = "Admin,CallCenter")]
        public Task<IActionResult> Delay(int id, [FromBody] object body) => UpdateOrderStatus(id, "Delayed");

        [HttpPut("{id}/deliver")]
        [Authorize(Roles = "Admin,Inventory")]
        public Task<IActionResult> Deliver(int id, [FromBody] object body) => UpdateOrderStatus(id, "Delivered");

        [HttpPut("{id}/confirm-payment")]
        [Authorize(Roles = "Admin,Accountant")]
        public Task<IActionResult> ConfirmPayment(int id, [FromQuery] int accountantUserId) => UpdatePaymentStatus(id, new PaymentUpdateDto { Status = "Received", AmountReceived = null });

        // PUT: api/orders/5/payment
        [HttpPut("{id}/payment")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        // [Authorize(Roles = "Admin")] - Authorization disabled for development
        public async Task<IActionResult> UpdatePaymentStatus(int id, [FromBody] PaymentUpdateDto paymentUpdate)
        {
            var order = await _orderRepository.GetByIdAsync(id);
            if (order == null)
            {
                return NotFound();
            }
            
            // Update payment status
            if (Enum.TryParse<PaymentStatus>(paymentUpdate.Status, true, out var paymentStatus))
            {
                order.PaymentStatus = paymentStatus;
                
                if (paymentStatus == PaymentStatus.Received && !order.PaymentReceivedDate.HasValue)
                {
                    order.PaymentReceivedDate = DateTime.UtcNow;
                    order.AmountReceived = paymentUpdate.AmountReceived ?? order.TotalAmount;
                    
                    // When payment is received, update order status to completed if already delivered
                    if (order.Status == OrderStatus.Delivered)
                    {
                        order.Status = OrderStatus.Completed;
                    }
                }
                
                order.UpdatedBy = User.Identity?.Name ?? "system";
                await _orderRepository.UpdateAsync(order);
                return NoContent();
            }
            
            return BadRequest("Invalid payment status");
        }
        
        // DELETE: api/orders/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        // [Authorize(Roles = "Admin")] - Authorization disabled for development
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var order = await _orderRepository.GetOrderWithItemsAsync(id);
            if (order == null)
            {
                return NotFound();
            }

            // Check if order can be deleted based on status
            if (order.Status == OrderStatus.Shipped || order.Status == OrderStatus.Delivered || order.Status == OrderStatus.Completed)
            {
                return BadRequest($"Cannot delete order in {order.Status} status. Only Pending or Processing orders can be deleted.");
            }
            
            // Check for related inventory movements
            var relatedMovements = await _inventoryMovementRepository.GetMovementsByOrderIdAsync(id);
            if (relatedMovements.Any())
            {
                // Soft delete by marking as cancelled instead of removing from database
                order.Status = OrderStatus.Cancelled;
                order.UpdatedAt = DateTime.UtcNow;
                order.UpdatedBy = User.Identity?.Name ?? "system";
                await _orderRepository.UpdateAsync(order);
                
                return Ok(new { message = "Order has inventory movements and cannot be fully deleted. Order has been marked as cancelled instead." });
            }

            // If no related inventory movements, proceed with deletion
            // If linked to an external order, clear linkage before deletion
            if (order.ExternalOrderId.HasValue)
            {
                order.ExternalOrderId = null;
                await _orderRepository.UpdateAsync(order);
            }
            await _orderRepository.DeleteAsync(id);
            return NoContent();
        }
        
        // Helper methods
        private decimal CalculateOrderTotal(Order order)
        {
            return order.SubTotal + order.TaxAmount + order.ShippingAmount - order.DiscountAmount;
        }

        // Manual mapping helper
        private OrderDto MapToOrderDto(Order order)
        {
            var orderDto = new OrderDto
            {
                Id = order.Id,
                CustomerId = order.CustomerId,
                CustomerName = order.Customer?.FullName ?? string.Empty,
                OrderDate = order.OrderDate,
                OrderStatus = order.Status.ToString(),
                RequiredDate = order.RequiredDate,
                ShippedDate = order.ShippedDate,
                DeliveredDate = order.DeliveredDate,
                ShippingAddress = $"{order.ShippingStreet}, {order.ShippingCity}, {order.ShippingState} {order.ShippingPostalCode}, {order.ShippingCountry}",
                SubTotal = order.SubTotal,
                TaxAmount = order.TaxAmount,
                ShippingAmount = order.ShippingAmount,
                DiscountAmount = order.DiscountAmount,
                TotalAmount = order.TotalAmount,
                Currency = order.Currency,
                PaymentMethod = order.PaymentMethod.ToString(),
                PaymentStatus = order.PaymentStatus.ToString(),
                PaymentReceivedDate = order.PaymentReceivedDate,
                AmountReceived = order.AmountReceived,
                ShippingProviderId = order.ShippingProviderId,
                ShippingProviderName = order.ShippingProvider?.Name,
                ExternalSystemName = order.ExternalOrder?.ExternalSystem?.Name,
                TrackingCode = order.TrackingCode,
                Notes = order.Notes,
                CreatedAt = order.CreatedAt,
                UpdatedAt = order.UpdatedAt,
                OrderItems = new List<OrderItemDto>()
            };

            if (order.Items != null)
            {
                foreach (var item in order.Items)
                {
                    orderDto.OrderItems.Add(new OrderItemDto
                    {
                        Id = item.Id,
                        ProductId = item.ProductId,
                        ProductSku = item.ProductSku,
                        ProductName = item.ProductName,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        Currency = item.Currency,
                        DiscountPercentage = item.DiscountPercentage,
                        LineTotal = item.LineTotal,
                        Notes = item.Notes ?? string.Empty
                    });
                }
            }

            return orderDto;
        }
    }

    public class PaymentUpdateDto
    {
        public string Status { get; set; } = string.Empty;
        public decimal? AmountReceived { get; set; }
    }
}