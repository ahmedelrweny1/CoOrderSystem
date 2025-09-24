using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CoOrderSystem.API.Data;
using CoOrderSystem.Core.DTOs.Requests;
using CoOrderSystem.Core.DTOs.Responses;
using CoOrderSystem.Core.Entities;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Linq;
using Microsoft.AspNetCore.Authorization;

namespace CoOrderSystem.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExternalOrdersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ExternalOrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<ExternalOrderDto>), 200)]
        [Authorize(Roles = "Admin,Accountant")]
        public async Task<ActionResult<IEnumerable<ExternalOrderDto>>> GetExternalOrders([FromQuery] int? externalSystemId, [FromQuery] string? status, [FromQuery] int? pageNumber, [FromQuery] int? pageSize)
        {
            var query = _context.ExternalOrders
                .Include(eo => eo.ExternalSystem)
                .AsQueryable();

            if (externalSystemId.HasValue)
            {
                query = query.Where(eo => eo.ExternalSystemId == externalSystemId.Value);
            }
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(eo => eo.Status == status);
            }

            var ordered = query.OrderByDescending(eo => eo.CreatedAt);

            // Optional pagination
            int page = Math.Max(1, pageNumber ?? 1);
            int size = Math.Clamp(pageSize ?? 20, 1, 200);
            var externalOrders = await ordered
                .Skip((page - 1) * size)
                .Take(size)
                .ToListAsync();

            var externalOrderDtos = new List<ExternalOrderDto>();
            foreach (var externalOrder in externalOrders)
            {
                externalOrderDtos.Add(MapToExternalOrderDto(externalOrder));
            }

            return externalOrderDtos;
        }

        [HttpGet("{id}")]
        [ProducesResponseType(typeof(ExternalOrderDto), 200)]
        [ProducesResponseType(404)]
        [Authorize(Roles = "Admin,Accountant")]
        public async Task<ActionResult<ExternalOrderDto>> GetExternalOrder(int id)
        {
            var externalOrder = await _context.ExternalOrders
                .Include(eo => eo.ExternalSystem)
                .FirstOrDefaultAsync(eo => eo.Id == id);

            if (externalOrder == null)
            {
                return NotFound();
            }

            return MapToExternalOrderDto(externalOrder);
        }

        [HttpGet("by-key")]
        [ProducesResponseType(typeof(ExternalOrderDto), 200)]
        [ProducesResponseType(404)]
        [Authorize(Roles = "Admin,Accountant")]
        public async Task<ActionResult<ExternalOrderDto>> GetExternalOrderByKey([FromQuery][Required] int systemId, [FromQuery][Required] string key)
        {
            var externalOrder = await _context.ExternalOrders
                .Include(eo => eo.ExternalSystem)
                .FirstOrDefaultAsync(eo => eo.ExternalSystemId == systemId && eo.ExternalOrderKey == key);

            if (externalOrder == null)
            {
                return NotFound();
            }
            return MapToExternalOrderDto(externalOrder);
        }

        [HttpGet("{id}/order")]
        [ProducesResponseType(typeof(OrderDto), 200)]
        [ProducesResponseType(404)]
        [Authorize(Roles = "Admin,Accountant")]
        public async Task<ActionResult<OrderDto>> GetLinkedOrder(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.Items)
                .ThenInclude(oi => oi.Product)
                .Include(o => o.ExternalOrder)
                    .ThenInclude(eo => eo.ExternalSystem)
                .FirstOrDefaultAsync(o => o.ExternalOrderId == id);

            if (order == null) return NotFound();

            // Minimal reuse: call OrdersController mapper pattern (inline simplified mapping here)
            var dto = new OrderDto
            {
                Id = order.Id,
                CustomerId = order.CustomerId,
                CustomerName = order.Customer?.FullName ?? string.Empty,
                OrderDate = order.OrderDate,
                RequiredDate = order.RequiredDate,
                ShippedDate = order.ShippedDate,
                DeliveredDate = order.DeliveredDate,
                OrderStatus = order.Status.ToString(),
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
                OrderItems = order.Items.Select(i => new OrderItemDto
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductSku = i.ProductSku,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    Currency = i.Currency,
                    DiscountPercentage = i.DiscountPercentage,
                    LineTotal = i.LineTotal,
                    Notes = i.Notes ?? string.Empty
                }).ToList()
            };

            return dto;
        }

        [HttpPost]
        [ProducesResponseType(typeof(ExternalOrderDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [AllowAnonymous] // inbound from integrations
        public async Task<ActionResult<ExternalOrderDto>> CreateExternalOrder(ExternalOrderCreateDto externalOrderDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Verify that the external system exists
            var externalSystem = await _context.ExternalSystems.FindAsync(externalOrderDto.ExternalSystemId);
            if (externalSystem == null)
            {
                return BadRequest("External system not found");
            }

            // Check if this external order already exists
            var existingOrder = await _context.ExternalOrders
                .FirstOrDefaultAsync(eo => 
                    eo.ExternalSystemId == externalOrderDto.ExternalSystemId && 
                    eo.ExternalOrderKey == externalOrderDto.ExternalOrderKey);
                    
            if (existingOrder != null)
            {
                return Conflict("External order with this key already exists");
            }

            // Create the external order
            var externalOrder = new ExternalOrder
            {
                ExternalSystemId = externalOrderDto.ExternalSystemId,
                ExternalOrderKey = externalOrderDto.ExternalOrderKey,
                RawJson = string.IsNullOrWhiteSpace(externalOrderDto.RawJson) ? "{}" : externalOrderDto.RawJson,
                Status = "Received",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = User.Identity?.Name ?? "system"
            };

            _context.ExternalOrders.Add(externalOrder);
            await _context.SaveChangesAsync();

            // Attempt auto-processing on creation using rawJson
            try
            {
                // Prevent duplicate processing if already linked
                var alreadyLinked = await _context.Orders.AnyAsync(o => o.ExternalOrderId == externalOrder.Id);
                if (!alreadyLinked)
                {
                    var mapped = TryMapExternalRawJson(externalOrder.RawJson);

                    // Basic validations
                    if (string.IsNullOrWhiteSpace(mapped.ExternalOrderId))
                        throw new InvalidOperationException("ExternalOrderId is required in rawJson.");
                    if (string.IsNullOrWhiteSpace(mapped.CustomerPhone))
                        throw new InvalidOperationException("Customer phone is required in rawJson.");
                    if (mapped.Items.Count == 0)
                        throw new InvalidOperationException("At least one order item is required.");

                    // Normalize phone
                    mapped.CustomerPhone = NormalizeSaudiPhone(mapped.CustomerPhone);

                    // Find or create customer
                    var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Phone == mapped.CustomerPhone);
                    if (customer == null)
                    {
                        customer = new Customer
                        {
                            ExternalCustomerId = mapped.ExternalCustomerId,
                            FullName = string.IsNullOrWhiteSpace(mapped.CustomerName) ? "Unknown" : mapped.CustomerName,
                            Phone = mapped.CustomerPhone,
                            Email = mapped.CustomerEmail,
                            Government = mapped.Government,
                            Street = mapped.Street ?? string.Empty,
                            City = mapped.City ?? string.Empty,
                            State = mapped.State ?? string.Empty,
                            PostalCode = mapped.PostalCode ?? string.Empty,
                            Country = mapped.Country ?? "Saudi Arabia",
                            CreatedAt = DateTime.UtcNow,
                            CreatedBy = User.Identity?.Name ?? "system"
                        };
                        _context.Customers.Add(customer);
                        await _context.SaveChangesAsync();
                    }

                    // Create internal order
                    var order = new Order
                    {
                        OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmssfff}",
                        ExternalOrderId = externalOrder.Id,
                        CustomerId = customer.Id,
                        OrderDate = DateTime.UtcNow,
                        Status = Core.Enums.OrderStatus.Pending,
                        ShippingStreet = customer.Street,
                        ShippingCity = customer.City,
                        ShippingState = customer.State,
                        ShippingPostalCode = customer.PostalCode,
                        ShippingCountry = customer.Country,
                        PaymentMethod = Core.Enums.PaymentMethod.COD,
                        PaymentStatus = Core.Enums.PaymentStatus.Pending,
                        ShippingProviderId = mapped.ShippingProviderId,
                        Currency = "SAR",
                        SubTotal = 0,
                        TaxAmount = 0,
                        ShippingAmount = mapped.ShippingAmount,
                        DiscountAmount = mapped.DiscountAmount,
                        TotalAmount = 0,
                        Items = new List<OrderItem>(),
                        Notes = Truncate(mapped.Notes, 1000),
                        CreatedBy = User.Identity?.Name ?? "system"
                    };

                    decimal subTotal = 0m;
                    foreach (var item in mapped.Items)
                    {
                        var product = await ResolveProductAsync(item);
                        if (product == null)
                            throw new InvalidOperationException($"Product not found for SKU '{item.Sku}' or ExternalProductId '{item.ExternalProductId}'.");
                        if (!product.IsActive)
                            throw new InvalidOperationException($"Product '{product.Name}' is not active.");

                        var availableQty = await _context.Inventories.Where(i => i.ProductId == product.Id).SumAsync(i => (int?)i.Quantity) ?? 0;
                        if (availableQty < item.Quantity)
                            throw new InvalidOperationException($"Insufficient stock for product {product.SKU}. Available: {availableQty}, requested: {item.Quantity}");

                        var unitPrice = product.BasePrice;
                        var lineTotal = unitPrice * item.Quantity;
                        if (item.DiscountPercentage.HasValue && item.DiscountPercentage.Value > 0)
                        {
                            lineTotal = lineTotal * (1 - (item.DiscountPercentage.Value / 100m));
                        }

                        order.Items.Add(new OrderItem
                        {
                            ProductId = product.Id,
                            ProductSku = product.SKU,
                            ProductName = product.Name,
                            Quantity = item.Quantity,
                            UnitPrice = unitPrice,
                            Currency = product.Currency,
                            DiscountPercentage = item.DiscountPercentage,
                            LineTotal = lineTotal
                        });

                        subTotal += lineTotal;
                    }

                    order.SubTotal = subTotal;
                    order.TotalAmount = order.SubTotal + order.TaxAmount + order.ShippingAmount - order.DiscountAmount;

                    _context.Orders.Add(order);
                    await _context.SaveChangesAsync();

                    // Mark external as processed
                    externalOrder.Status = "Processed";
                    externalOrder.ProcessedAt = DateTime.UtcNow;
                    externalOrder.ErrorMessage = null;
                    externalOrder.UpdatedAt = DateTime.UtcNow;
                    externalOrder.UpdatedBy = User.Identity?.Name ?? "system";

                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                externalOrder.Status = "Failed";
                externalOrder.ErrorMessage = "[" + CategorizeProcessingError(ex) + "] " + ex.Message;
                externalOrder.UpdatedAt = DateTime.UtcNow;
                externalOrder.UpdatedBy = User.Identity?.Name ?? "system";
                await _context.SaveChangesAsync();
            }

            // Return the created external order (now possibly Processed/Failed)
            return CreatedAtAction(
                nameof(GetExternalOrder), 
                new { id = externalOrder.Id }, 
                MapToExternalOrderDto(externalOrder)
            );
        }

        [HttpPut("{id}/process")]
        [ProducesResponseType(typeof(ExternalOrderDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [Authorize(Roles = "Admin,Accountant")]
        public async Task<ActionResult<ExternalOrderDto>> ProcessExternalOrder(int id)
        {
            var externalOrder = await _context.ExternalOrders
                .Include(eo => eo.ExternalSystem)
                .FirstOrDefaultAsync(eo => eo.Id == id);

            if (externalOrder == null)
            {
                return NotFound();
            }

            // Prevent duplicate processing if already linked to an internal order
            var alreadyLinked = await _context.Orders.AnyAsync(o => o.ExternalOrderId == id);
            if (alreadyLinked && externalOrder.Status == "Processed")
            {
                return BadRequest("External order already processed and linked to an internal order.");
            }

            // Allow processing for Received or Failed (so webhooks can process immediately)
            if (externalOrder.Status != "Received" && externalOrder.Status != "Failed")
            {
                return BadRequest($"External order is already in status: {externalOrder.Status}");
            }

            try
            {
                // Parse and map raw JSON into internal structures
                var mapped = TryMapExternalRawJson(externalOrder.RawJson);

                // Validate essential fields
                if (string.IsNullOrWhiteSpace(mapped.ExternalOrderId))
                {
                    throw new InvalidOperationException("ExternalOrderId is required in rawJson.");
                }
                if (string.IsNullOrWhiteSpace(mapped.CustomerPhone))
                {
                    throw new InvalidOperationException("Customer phone is required in rawJson.");
                }
                if (mapped.Items.Count == 0)
                {
                    throw new InvalidOperationException("At least one order item is required.");
                }

                // Normalize phone number (basic KSA formatting)
                mapped.CustomerPhone = NormalizeSaudiPhone(mapped.CustomerPhone);

                // Find or create customer (by phone)
                var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Phone == mapped.CustomerPhone);
                if (customer == null)
                {
                    customer = new Customer
                    {
                        ExternalCustomerId = mapped.ExternalCustomerId,
                        FullName = string.IsNullOrWhiteSpace(mapped.CustomerName) ? "Unknown" : mapped.CustomerName,
                        Phone = mapped.CustomerPhone,
                        Email = mapped.CustomerEmail,
                        Government = mapped.Government,
                        Street = mapped.Street ?? string.Empty,
                        City = mapped.City ?? string.Empty,
                        State = mapped.State ?? string.Empty,
                        PostalCode = mapped.PostalCode ?? string.Empty,
                        Country = mapped.Country ?? "Saudi Arabia",
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = User.Identity?.Name ?? "system"
                    };
                    _context.Customers.Add(customer);
                    await _context.SaveChangesAsync();
                }

                // Create internal order draft
                var order = new Order
                {
                    OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmssfff}",
                    ExternalOrderId = externalOrder.Id,
                    CustomerId = customer.Id,
                    OrderDate = DateTime.UtcNow,
                    Status = Core.Enums.OrderStatus.Pending,
                    ShippingStreet = customer.Street,
                    ShippingCity = customer.City,
                    ShippingState = customer.State,
                    ShippingPostalCode = customer.PostalCode,
                    ShippingCountry = customer.Country,
                    PaymentMethod = Core.Enums.PaymentMethod.COD,
                    PaymentStatus = Core.Enums.PaymentStatus.Pending,
                    ShippingProviderId = mapped.ShippingProviderId,
                    Currency = "SAR",
                    SubTotal = 0,
                    TaxAmount = 0,
                    ShippingAmount = mapped.ShippingAmount,
                    DiscountAmount = mapped.DiscountAmount,
                    TotalAmount = 0,
                    Items = new List<OrderItem>(),
                    Notes = Truncate(mapped.Notes, 1000),
                    CreatedBy = User.Identity?.Name ?? "system"
                };

                // Resolve products and build items; basic stock check
                decimal subTotal = 0m;
                foreach (var item in mapped.Items)
                {
                    var product = await ResolveProductAsync(item);
                    if (product == null)
                    {
                        throw new InvalidOperationException($"Product not found for SKU '{item.Sku}' or ExternalProductId '{item.ExternalProductId}'.");
                    }
                    if (!product.IsActive)
                    {
                        throw new InvalidOperationException($"Product '{product.Name}' is not active.");
                    }

                    // Sum available inventory across warehouses
                    var availableQty = await _context.Inventories.Where(i => i.ProductId == product.Id).SumAsync(i => (int?)i.Quantity) ?? 0;
                    if (availableQty < item.Quantity)
                    {
                        throw new InvalidOperationException($"Insufficient stock for product {product.SKU}. Available: {availableQty}, requested: {item.Quantity}");
                    }

                    var unitPrice = product.BasePrice;
                    var lineTotal = unitPrice * item.Quantity;
                    if (item.DiscountPercentage.HasValue && item.DiscountPercentage.Value > 0)
                    {
                        lineTotal = lineTotal * (1 - (item.DiscountPercentage.Value / 100m));
                    }

                    var orderItem = new OrderItem
                    {
                        ProductId = product.Id,
                        ProductSku = product.SKU,
                        ProductName = product.Name,
                        Quantity = item.Quantity,
                        UnitPrice = unitPrice,
                        Currency = product.Currency,
                        DiscountPercentage = item.DiscountPercentage,
                        LineTotal = lineTotal
                    };

                    order.Items.Add(orderItem);
                    subTotal += lineTotal;
                }

                order.SubTotal = subTotal;
                order.TotalAmount = order.SubTotal + order.TaxAmount + order.ShippingAmount - order.DiscountAmount;

                // Save internal order
                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                // Mark external order as processed
                externalOrder.Status = "Processed";
                externalOrder.ProcessedAt = DateTime.UtcNow;
                externalOrder.ErrorMessage = null;
                externalOrder.UpdatedAt = DateTime.UtcNow;
                externalOrder.UpdatedBy = User.Identity?.Name ?? "system";
                
                await _context.SaveChangesAsync();
                
                return Ok(MapToExternalOrderDto(externalOrder));
            }
            catch (Exception ex)
            {
                // Log the error and update the external order status
                externalOrder.Status = "Failed";
                externalOrder.ErrorMessage = "[" + CategorizeProcessingError(ex) + "] " + ex.Message;
                externalOrder.UpdatedAt = DateTime.UtcNow;
                externalOrder.UpdatedBy = User.Identity?.Name ?? "system";
                
                await _context.SaveChangesAsync();
                
                return StatusCode(500, "Error processing external order: " + ex.Message);
            }
        }

        [HttpPut("{id}/retry")]
        [ProducesResponseType(typeof(ExternalOrderDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin,Accountant")]
        public Task<ActionResult<ExternalOrderDto>> RetryExternalOrder(int id) => ProcessExternalOrder(id);

        private static string NormalizeSaudiPhone(string phone)
        {
            // More generic normalization: handle KSA and Egypt; otherwise return +digits
            var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
            if (string.IsNullOrEmpty(digits)) return phone ?? string.Empty;
            if ((phone ?? string.Empty).StartsWith("+")) return phone; // already normalized
            if (digits.StartsWith("966")) return "+" + digits; // KSA with country code
            if (digits.StartsWith("20")) return "+" + digits; // Egypt with country code
            if (digits.StartsWith("05")) return "+966" + digits.TrimStart('0'); // KSA local
            if (digits.StartsWith("5")) return "+966" + digits; // KSA local without leading 0
            if (digits.StartsWith("01")) return "+20" + digits.TrimStart('0'); // Egypt local
            return "+" + digits; // fallback
        }

        private class MappedExternalOrder
        {
            public string ExternalOrderId { get; set; } = string.Empty;
            public string? ExternalCustomerId { get; set; }
            public string CustomerName { get; set; } = string.Empty;
            public string CustomerPhone { get; set; } = string.Empty;
            public string? CustomerEmail { get; set; }
            public string? Government { get; set; }
            public string? Street { get; set; }
            public string? City { get; set; }
            public string? State { get; set; }
            public string? PostalCode { get; set; }
            public string? Country { get; set; }
            public int? ShippingProviderId { get; set; }
            public decimal ShippingAmount { get; set; }
            public decimal DiscountAmount { get; set; }
            public string? Notes { get; set; }
            public List<MappedItem> Items { get; set; } = new List<MappedItem>();
        }

        private class MappedItem
        {
            public string? Sku { get; set; }
            public string? ExternalProductId { get; set; }
            public int? ProductId { get; set; }
            public int Quantity { get; set; }
            public decimal? DiscountPercentage { get; set; }
        }

        private MappedExternalOrder TryMapExternalRawJson(string rawJson)
        {
            // Try to be resilient to shape differences from external systems
            var mapped = new MappedExternalOrder();
            if (string.IsNullOrWhiteSpace(rawJson)) return mapped;

            using var doc = JsonDocument.Parse(rawJson);
            var root = doc.RootElement;

            // Order-level fields
            mapped.ExternalOrderId = GetString(root, new[] { "externalOrderId", "id", "order_id", "number", "name" }) ?? string.Empty;
            mapped.ShippingAmount = GetDecimal(root, new[] { "shippingAmount", "shipping_price", "shipping", "shipping_cost" }) ?? 0m;
            mapped.DiscountAmount = GetDecimal(root, new[] { "discountAmount", "discount", "total_discount" }) ?? 0m;
            mapped.ShippingProviderId = GetInt(root, new[] { "shippingProviderId" });
            mapped.Notes = GetString(root, new[] { "notes", "note" });

            // Customer block
            var customer = GetObject(root, new[] { "customer", "billing_address", "shipping_address" });
            if (customer.ValueKind != JsonValueKind.Undefined)
            {
                mapped.ExternalCustomerId = GetString(customer, new[] { "externalCustomerId", "id", "customer_id" });
                mapped.CustomerName = GetString(customer, new[] { "fullName", "name", "first_name" }) ?? string.Empty;
                var lastName = GetString(customer, new[] { "last_name" });
                if (!string.IsNullOrEmpty(lastName) && !string.IsNullOrEmpty(mapped.CustomerName))
                {
                    mapped.CustomerName = (mapped.CustomerName + " " + lastName).Trim();
                }
                mapped.CustomerPhone = GetString(customer, new[] { "phone", "mobile", "contact_phone" }) ?? string.Empty;
                mapped.CustomerEmail = GetString(customer, new[] { "email" });
                mapped.Government = GetString(customer, new[] { "government", "state" });
                mapped.Street = GetString(customer, new[] { "street", "address1", "address" });
                mapped.City = GetString(customer, new[] { "city" });
                mapped.State = GetString(customer, new[] { "state", "province" });
                mapped.PostalCode = GetString(customer, new[] { "postalCode", "zip", "postal_code" });
                mapped.Country = GetString(customer, new[] { "country" });
            }
            else
            {
                // Fallback: EasyOrder-style top-level customer fields
                mapped.CustomerName = GetString(root, new[] { "full_name", "name" }) ?? mapped.CustomerName;
                mapped.CustomerPhone = GetString(root, new[] { "phone" }) ?? mapped.CustomerPhone;
                mapped.Government = GetString(root, new[] { "government" }) ?? mapped.Government;
                mapped.Street = GetString(root, new[] { "address" }) ?? mapped.Street;
            }

            // Unconditional second-chance fallbacks (some payloads include both blocks but only fill root)
            if (string.IsNullOrWhiteSpace(mapped.CustomerPhone))
            {
                mapped.CustomerPhone = GetString(root, new[] { "phone" }) ?? mapped.CustomerPhone;
            }
            if (string.IsNullOrWhiteSpace(mapped.CustomerName))
            {
                mapped.CustomerName = GetString(root, new[] { "full_name", "name" }) ?? mapped.CustomerName;
            }

            // Items array
            var items = GetArray(root, new[] { "items", "line_items", "products", "cart_items" });
            foreach (var el in items)
            {
                var mi = new MappedItem
                {
                    Sku = GetString(el, new[] { "sku", "SKU", "internalSku", "product_sku" }),
                    ExternalProductId = GetString(el, new[] { "externalProductId", "id", "product_id" }),
                    ProductId = GetInt(el, new[] { "productId" }),
                    Quantity = GetInt(el, new[] { "quantity", "qty" }) ?? 0,
                    DiscountPercentage = GetDecimal(el, new[] { "discountPercentage", "discount" })
                };
                // Fallbacks for EasyOrder nested structures
                if (string.IsNullOrWhiteSpace(mi.Sku))
                {
                    var p = GetObject(el, new[] { "product" });
                    if (p.ValueKind != JsonValueKind.Undefined)
                    {
                        mi.Sku = GetString(p, new[] { "sku", "taager_code" }) ?? mi.Sku;
                        mi.ExternalProductId = GetString(p, new[] { "externalProductId", "id" }) ?? mi.ExternalProductId;
                    }
                    var v = GetObject(el, new[] { "variant" });
                    if (v.ValueKind != JsonValueKind.Undefined && string.IsNullOrWhiteSpace(mi.Sku))
                    {
                        mi.Sku = GetString(v, new[] { "sku", "taager_code" }) ?? mi.Sku;
                    }
                }
                mapped.Items.Add(mi);
            }

            return mapped;
        }

        private async Task<Product?> ResolveProductAsync(MappedItem item)
        {
            // Try ProductId
            if (item.ProductId.HasValue)
            {
                return await _context.Products.FindAsync(item.ProductId.Value);
            }

            // Try by SKU
            if (!string.IsNullOrWhiteSpace(item.Sku))
            {
                var sku = item.Sku.Trim();
                var bySku = await _context.Products.FirstOrDefaultAsync(p => p.SKU == sku || p.ExternalSku == sku);
                if (bySku != null) return bySku;
            }

            // Try by external product id
            if (!string.IsNullOrWhiteSpace(item.ExternalProductId))
            {
                var extId = item.ExternalProductId.Trim();
                var byExt = await _context.Products.FirstOrDefaultAsync(p => p.ExternalProductId == extId);
                if (byExt != null) return byExt;
            }

            return null;
        }

        private static string? GetString(JsonElement obj, string[] keys)
        {
            foreach (var k in keys)
            {
                if (obj.TryGetProperty(k, out var el) && el.ValueKind == JsonValueKind.String)
                {
                    return el.GetString();
                }
            }
            return null;
        }

        private static int? GetInt(JsonElement obj, string[] keys)
        {
            foreach (var k in keys)
            {
                if (obj.TryGetProperty(k, out var el))
                {
                    if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var v)) return v;
                    if (el.ValueKind == JsonValueKind.String && int.TryParse(el.GetString(), out var vs)) return vs;
                }
            }
            return null;
        }

        private static decimal? GetDecimal(JsonElement obj, string[] keys)
        {
            foreach (var k in keys)
            {
                if (obj.TryGetProperty(k, out var el))
                {
                    if (el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out var v)) return v;
                    if (el.ValueKind == JsonValueKind.String && decimal.TryParse(el.GetString(), out var vs)) return vs;
                }
            }
            return null;
        }

        private static JsonElement GetObject(JsonElement obj, string[] keys)
        {
            foreach (var k in keys)
            {
                if (obj.TryGetProperty(k, out var el) && el.ValueKind == JsonValueKind.Object) return el;
            }
            return default;
        }

        private static JsonElement.ArrayEnumerator GetArray(JsonElement obj, string[] keys)
        {
            foreach (var k in keys)
            {
                if (obj.TryGetProperty(k, out var el) && el.ValueKind == JsonValueKind.Array) return el.EnumerateArray();
            }
            return default;
        }

        private static string? Truncate(string? value, int maxLen)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return value.Length <= maxLen ? value : value.Substring(0, maxLen);
        }

        private static string CategorizeProcessingError(Exception ex)
        {
            var message = ex.Message.ToLowerInvariant();
            if (message.Contains("invalid-sku") || message.Contains("product not found") || message.Contains("sku")) return "InvalidSKU";
            if (message.Contains("insufficient stock") || message.Contains("stock")) return "OutOfStock";
            if (message.Contains("phone") || message.Contains("customer") || message.Contains("address")) return "BadCustomer";
            if (message.Contains("json") || message.Contains("parse") || message.Contains("deserialize")) return "ParseError";
            return "Unknown";
        }
        // Helper methods
        private ExternalOrderDto MapToExternalOrderDto(ExternalOrder externalOrder)
        {
            return new ExternalOrderDto
            {
                Id = externalOrder.Id,
                ExternalSystemId = externalOrder.ExternalSystemId,
                ExternalSystemName = externalOrder.ExternalSystem?.Name ?? string.Empty,
                ExternalOrderKey = externalOrder.ExternalOrderKey,
                Status = externalOrder.Status,
                ProcessedAt = externalOrder.ProcessedAt,
                ErrorMessage = externalOrder.ErrorMessage,
                OrderId = _context.Orders.Where(o => o.ExternalOrderId == externalOrder.Id).Select(o => (int?)o.Id).FirstOrDefault(),
                CreatedAt = externalOrder.CreatedAt,
                UpdatedAt = externalOrder.UpdatedAt
            };
        }
    }
}