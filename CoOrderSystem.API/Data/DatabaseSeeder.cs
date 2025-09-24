using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using CoOrderSystem.Core.Entities;
using CoOrderSystem.Core.Enums;

namespace CoOrderSystem.API.Data
{
    public static class DatabaseSeeder
    {
        public static async Task SeedDatabaseAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // Apply migrations and ensure database is created
            dbContext.Database.Migrate();

            // Only seed if the database is empty
            if (!await dbContext.Products.AnyAsync() && 
                !await dbContext.Customers.AnyAsync() && 
                !await dbContext.Orders.AnyAsync())
            {
                // Seed External Systems
                var externalSystems = GenerateExternalSystems();
                await dbContext.ExternalSystems.AddRangeAsync(externalSystems);
                await dbContext.SaveChangesAsync();
                
                // Seed Warehouses
                var warehouses = GenerateWarehouses();
                await dbContext.Warehouses.AddRangeAsync(warehouses);
                await dbContext.SaveChangesAsync();

                // Seed ShippingProviders
                var shippingProviders = GenerateShippingProviders();
                await dbContext.ShippingProviders.AddRangeAsync(shippingProviders);
                await dbContext.SaveChangesAsync();

                // Seed Products
                var products = GenerateProducts();
                await dbContext.Products.AddRangeAsync(products);
                await dbContext.SaveChangesAsync();

                // Seed Customers
                var customers = GenerateCustomers();
                await dbContext.Customers.AddRangeAsync(customers);
                await dbContext.SaveChangesAsync();

                // Seed Inventory
                var inventories = GenerateInventory(products, warehouses);
                await dbContext.Inventories.AddRangeAsync(inventories);
                await dbContext.SaveChangesAsync();

                // Seed Orders
                var orders = GenerateOrders(customers, products, shippingProviders);
                await dbContext.Orders.AddRangeAsync(orders);
                await dbContext.SaveChangesAsync();
                
                // Seed External Orders and link to Orders (persisted linkage)
                var externalOrders = GenerateExternalOrders(externalSystems, orders);
                await dbContext.ExternalOrders.AddRangeAsync(externalOrders);
                await dbContext.SaveChangesAsync();

                // After external orders are saved, link orders to their external orders by key
                foreach (var eo in externalOrders.Where(e => e.Status == "Processed"))
                {
                    var linkedOrder = orders.FirstOrDefault(o =>
                        eo.RawJson.Contains(o.Customer.FullName) && eo.ExternalOrderKey.EndsWith(o.Id.ToString()) == false);
                    // Fallback: simple index-based mapping (first 5 in GenerateExternalOrders were intended to match)
                    if (linkedOrder != null)
                    {
                        linkedOrder.ExternalOrderId = eo.Id;
                    }
                }
                await dbContext.SaveChangesAsync();
            }
        }
        
        private static List<ExternalSystem> GenerateExternalSystems()
        {
            return new List<ExternalSystem>
            {
                new ExternalSystem
                {
                    Name = "Shopify",
                    SystemType = ExternalSystemType.Shopify,
                    ApiEndpoint = "https://api.shopify.com/v1",
                    ApiKey = "shopify_api_key_123456",
                    WebhookSecret = "shopify_webhook_secret_789012",
                    IsActive = true,
                    Notes = "Main Shopify store integration",
                    CreatedBy = "system"
                },
                new ExternalSystem
                {
                    Name = "WooCommerce",
                    SystemType = ExternalSystemType.WooCommerce,
                    ApiEndpoint = "https://example.com/wp-json/wc/v3",
                    ApiKey = "woocommerce_api_key_654321",
                    WebhookSecret = "woocommerce_webhook_secret_987654",
                    IsActive = true,
                    Notes = "WordPress store integration",
                    CreatedBy = "system"
                },
                new ExternalSystem
                {
                    Name = "Custom API",
                    SystemType = ExternalSystemType.Other,
                    ApiEndpoint = "https://customapi.example.com/orders",
                    ApiKey = "custom_api_key_111222",
                    WebhookSecret = "custom_webhook_secret_333444",
                    IsActive = true,
                    Notes = "Custom integration with partner website",
                    CreatedBy = "system"
                }
            };
        }
        
        private static List<ExternalOrder> GenerateExternalOrders(List<ExternalSystem> externalSystems, List<Order> orders)
        {
            var random = new Random(123);
            var externalOrders = new List<ExternalOrder>();
            
            // Create some external orders that are linked to internal orders
            for (int i = 0; i < 5; i++)
            {
                if (i < orders.Count)
                {
                    var externalSystem = externalSystems[random.Next(externalSystems.Count)];
                    var order = orders[i];
                    
                    var externalOrder = new ExternalOrder
                    {
                        ExternalSystemId = externalSystem.Id,
                        ExternalOrderKey = $"EXT-ORDER-{10000 + i}",
                        RawJson = $"{{\"orderId\": \"EXT-ORDER-{10000 + i}\", \"customerName\": \"{order.Customer.FullName}\", \"items\": [{GenerateItemsJson(order)}], \"total\": {order.TotalAmount}}}",
                        Status = "Processed",
                        ProcessedAt = DateTime.UtcNow.AddHours(-random.Next(1, 48)),
                        CreatedAt = DateTime.UtcNow.AddHours(-random.Next(48, 96)),
                        CreatedBy = "system"
                    };
                    
                    externalOrders.Add(externalOrder);
                    
                    // Note: we will assign Order.ExternalOrderId after saving external orders
                }
            }
            
            // Create some external orders that are not yet processed
            for (int i = 0; i < 3; i++)
            {
                var externalSystem = externalSystems[random.Next(externalSystems.Count)];
                
                var externalOrder = new ExternalOrder
                {
                    ExternalSystemId = externalSystem.Id,
                    ExternalOrderKey = $"EXT-ORDER-{20000 + i}",
                    RawJson = $"{{\"orderId\": \"EXT-ORDER-{20000 + i}\", \"customerName\": \"New Customer {i+1}\", \"items\": [{GenerateNewItemsJson(random)}], \"total\": {random.Next(100, 2000)}}}",
                    Status = "Received",
                    CreatedAt = DateTime.UtcNow.AddHours(-random.Next(1, 24)),
                    CreatedBy = "system"
                };
                
                externalOrders.Add(externalOrder);
            }
            
            // Create an external order with error
            var errorExternalOrder = new ExternalOrder
            {
                ExternalSystemId = externalSystems[random.Next(externalSystems.Count)].Id,
                ExternalOrderKey = "EXT-ORDER-ERROR-1",
                RawJson = "{\"orderId\": \"EXT-ORDER-ERROR-1\", \"customerName\": \"Error Customer\", \"items\": [{\"sku\": \"INVALID-SKU\", \"quantity\": 1, \"price\": 99.99}], \"total\": 99.99}",
                Status = "Failed",
                ProcessedAt = DateTime.UtcNow.AddHours(-random.Next(1, 12)),
                ErrorMessage = "Product with SKU 'INVALID-SKU' not found in the system",
                CreatedAt = DateTime.UtcNow.AddHours(-random.Next(12, 24)),
                CreatedBy = "system",
                UpdatedAt = DateTime.UtcNow.AddHours(-random.Next(1, 12)),
                UpdatedBy = "system"
            };
            
            externalOrders.Add(errorExternalOrder);
            
            return externalOrders;
        }
        
        private static string GenerateItemsJson(Order order)
        {
            var itemsJson = new List<string>();
            
            foreach (var item in order.Items)
            {
                itemsJson.Add($"{{\"sku\": \"{item.ProductSku}\", \"quantity\": {item.Quantity}, \"price\": {item.UnitPrice}}}");
            }
            
            return string.Join(",", itemsJson);
        }
        
        private static string GenerateNewItemsJson(Random random)
        {
            var itemsJson = new List<string>();
            var itemCount = random.Next(1, 4);
            
            for (int i = 0; i < itemCount; i++)
            {
                var sku = $"SKU-{random.Next(1000, 9999)}";
                var quantity = random.Next(1, 5);
                var price = Math.Round(random.Next(50, 500) + random.NextDouble(), 2);
                
                itemsJson.Add($"{{\"sku\": \"{sku}\", \"quantity\": {quantity}, \"price\": {price}}}");
            }
            
            return string.Join(",", itemsJson);
        }

        private static List<Warehouse> GenerateWarehouses()
        {
            return new List<Warehouse>
            {
                new Warehouse 
                { 
                    Name = "Main Warehouse", 
                    Address = "123 Main Street", 
                    City = "Riyadh", 
                    State = "Riyadh Province", 
                    PostalCode = "12345", 
                    Country = "Saudi Arabia", 
                    Phone = "+966 11 123 4567", 
                    Email = "warehouse@example.com", 
                    IsActive = true, 
                    CreatedBy = "system" 
                },
                new Warehouse 
                { 
                    Name = "East Region Warehouse", 
                    Address = "456 East Road", 
                    City = "Dammam", 
                    State = "Eastern Province", 
                    PostalCode = "31952", 
                    Country = "Saudi Arabia", 
                    Phone = "+966 13 456 7890", 
                    Email = "east@example.com", 
                    IsActive = true, 
                    CreatedBy = "system" 
                }
            };
        }

        private static List<ShippingProvider> GenerateShippingProviders()
        {
            return new List<ShippingProvider>
            {
                new ShippingProvider 
                { 
                    Name = "Standard Shipping", 
                    Description = "Regular shipping service (3-5 business days)", 
                    BaseFee = 15.00m, 
                    RatePerKg = 2.50m, 
                    Phone = "+966 11 222 3333", 
                    Email = "standard@shipping.com", 
                    IsActive = true, 
                    CreatedBy = "system" 
                },
                new ShippingProvider 
                { 
                    Name = "Express Delivery", 
                    Description = "Fast shipping service (1-2 business days)", 
                    BaseFee = 25.00m, 
                    RatePerKg = 5.00m, 
                    Phone = "+966 11 444 5555", 
                    Email = "express@shipping.com", 
                    IsActive = true, 
                    CreatedBy = "system" 
                },
                new ShippingProvider 
                { 
                    Name = "Economy Shipping", 
                    Description = "Budget-friendly shipping (5-7 business days)", 
                    BaseFee = 10.00m, 
                    RatePerKg = 1.50m, 
                    Phone = "+966 11 666 7777", 
                    Email = "economy@shipping.com", 
                    IsActive = true, 
                    CreatedBy = "system" 
                }
            };
        }

        private static List<Product> GenerateProducts()
        {
            return new List<Product>
            {
                new Product { Name = "Laptop Pro", Description = "High-performance laptop for professionals", BasePrice = 1299.99m, CostPrice = 1000m, SKU = "LP-001", IsActive = true, CreatedBy = "system" },
                new Product { Name = "Smartphone X", Description = "Latest smartphone with advanced features", BasePrice = 899.99m, CostPrice = 700m, SKU = "SP-001", IsActive = true, CreatedBy = "system" },
                new Product { Name = "Wireless Headphones", Description = "Noise-cancelling wireless headphones", BasePrice = 199.99m, CostPrice = 120m, SKU = "WH-001", IsActive = true, CreatedBy = "system" },
                new Product { Name = "Tablet Pro", Description = "Professional tablet with stylus support", BasePrice = 799.99m, CostPrice = 600m, SKU = "TP-001", IsActive = true, CreatedBy = "system" },
                new Product { Name = "Smart Watch", Description = "Fitness and health tracking smart watch", BasePrice = 299.99m, CostPrice = 180m, SKU = "SW-001", IsActive = true, CreatedBy = "system" },
                new Product { Name = "Wireless Earbuds", Description = "Compact wireless earbuds with charging case", BasePrice = 149.99m, CostPrice = 80m, SKU = "WE-001", IsActive = true, CreatedBy = "system" },
                new Product { Name = "Desktop Computer", Description = "High-performance desktop for gaming and work", BasePrice = 1499.99m, CostPrice = 1100m, SKU = "DC-001", IsActive = true, CreatedBy = "system" },
                new Product { Name = "External Hard Drive", Description = "1TB portable external hard drive", BasePrice = 89.99m, CostPrice = 45m, SKU = "EH-001", IsActive = true, CreatedBy = "system" },
                new Product { Name = "Wireless Mouse", Description = "Ergonomic wireless mouse", BasePrice = 49.99m, CostPrice = 20m, SKU = "WM-001", IsActive = true, CreatedBy = "system" },
                new Product { Name = "Bluetooth Speaker", Description = "Portable bluetooth speaker with deep bass", BasePrice = 129.99m, CostPrice = 65m, SKU = "BS-001", IsActive = true, CreatedBy = "system" }
            };
        }

        private static List<Customer> GenerateCustomers()
        {
            return new List<Customer>
            {
                new Customer { FullName = "Ahmed Al-Saud", Email = "ahmed@example.com", Phone = "050-123-4567", Street = "123 King Fahd Road", City = "Riyadh", State = "Riyadh Province", PostalCode = "12345", Country = "Saudi Arabia", IsActive = true, CreatedBy = "system" },
                new Customer { FullName = "Mohammed Al-Qahtani", Email = "mohammed@example.com", Phone = "055-234-5678", Street = "456 Olaya Street", City = "Riyadh", State = "Riyadh Province", PostalCode = "12346", Country = "Saudi Arabia", IsActive = true, CreatedBy = "system" },
                new Customer { FullName = "Sara Al-Otaibi", Email = "sara@example.com", Phone = "054-345-6789", Street = "789 Tahlia Street", City = "Jeddah", State = "Makkah Province", PostalCode = "23456", Country = "Saudi Arabia", IsActive = true, CreatedBy = "system" },
                new Customer { FullName = "Fatima Al-Ghamdi", Email = "fatima@example.com", Phone = "056-456-7890", Street = "321 Corniche Road", City = "Jeddah", State = "Makkah Province", PostalCode = "23457", Country = "Saudi Arabia", IsActive = true, CreatedBy = "system" },
                new Customer { FullName = "Khalid Al-Harbi", Email = "khalid@example.com", Phone = "059-567-8901", Street = "654 Prince Sultan Road", City = "Dammam", State = "Eastern Province", PostalCode = "31952", Country = "Saudi Arabia", IsActive = true, CreatedBy = "system" },
                new Customer { FullName = "Noura Al-Shammari", Email = "noura@example.com", Phone = "058-678-9012", Street = "987 King Abdullah Road", City = "Dammam", State = "Eastern Province", PostalCode = "31953", Country = "Saudi Arabia", IsActive = true, CreatedBy = "system" },
                new Customer { FullName = "Abdullah Al-Dosari", Email = "abdullah@example.com", Phone = "057-789-0123", Street = "246 Prince Mohammed Road", City = "Khobar", State = "Eastern Province", PostalCode = "31952", Country = "Saudi Arabia", IsActive = true, CreatedBy = "system" },
                new Customer { FullName = "Layla Al-Zahrani", Email = "layla@example.com", Phone = "053-890-1234", Street = "135 King Khalid Road", City = "Abha", State = "Asir Province", PostalCode = "62521", Country = "Saudi Arabia", IsActive = true, CreatedBy = "system" },
                new Customer { FullName = "Omar Al-Maliki", Email = "omar@example.com", Phone = "052-901-2345", Street = "579 Medina Road", City = "Mecca", State = "Makkah Province", PostalCode = "24231", Country = "Saudi Arabia", IsActive = true, CreatedBy = "system" },
                new Customer { FullName = "Aisha Al-Rashidi", Email = "aisha@example.com", Phone = "051-012-3456", Street = "864 University Road", City = "Riyadh", State = "Riyadh Province", PostalCode = "12347", Country = "Saudi Arabia", IsActive = true, CreatedBy = "system" }
            };
        }

        private static List<Inventory> GenerateInventory(List<Product> products, List<Warehouse> warehouses)
        {
            var random = new Random(123);
            var inventories = new List<Inventory>();

            foreach (var product in products)
            {
                foreach (var warehouse in warehouses)
                {
                    inventories.Add(new Inventory
                    {
                        ProductId = product.Id,
                        WarehouseId = warehouse.Id,
                        Quantity = random.Next(10, 100),
                        ReorderLevel = 10,
                        Location = $"Aisle {random.Next(1, 10)}-Shelf {random.Next(1, 20)}",
                        IsActive = true,
                        CreatedBy = "system"
                    });
                }
            }

            return inventories;
        }

        private static List<Order> GenerateOrders(List<Customer> customers, List<Product> products, List<ShippingProvider> shippingProviders)
        {
            var random = new Random(123); // Seed for reproducible results
            var orders = new List<Order>();

            // Create 10 orders, one for each customer
            foreach (var customer in customers)
            {
                // Create order
                var order = new Order
                {
                    CustomerId = customer.Id,
                    OrderDate = DateTime.Now.AddDays(-random.Next(1, 30)),
                    Status = GetRandomOrderStatus(random),
                    ShippingStreet = customer.Street,
                    ShippingCity = customer.City,
                    ShippingState = customer.State,
                    ShippingPostalCode = customer.PostalCode,
                    ShippingCountry = customer.Country,
                    PaymentMethod = PaymentMethod.COD,
                    PaymentStatus = PaymentStatus.COD,
                    ShippingProviderId = shippingProviders[random.Next(shippingProviders.Count)].Id,
                    TotalAmount = 0, // Will calculate below
                    SubTotal = 0,
                    TaxAmount = 0,
                    ShippingAmount = random.Next(10, 30),
                    DiscountAmount = 0,
                    CreatedBy = "system",
                    Items = new List<OrderItem>()
                };

                // Add 1-3 random products to each order
                var numProducts = random.Next(1, 4);
                var shuffledProducts = products.OrderBy(x => random.Next()).Take(numProducts).ToList();
                
                decimal subTotal = 0;
                foreach (var product in shuffledProducts)
                {
                    int quantity = random.Next(1, 4);
                    decimal discountPercentage = random.Next(0, 3) == 0 ? random.Next(5, 20) : 0; // 1/3 chance of getting discount
                    
                    var orderItem = new OrderItem
                    {
                        ProductId = product.Id,
                        ProductSku = product.SKU,
                        ProductName = product.Name,
                        Quantity = quantity,
                        UnitPrice = product.BasePrice,
                        Currency = product.Currency,
                        DiscountPercentage = discountPercentage > 0 ? discountPercentage : null,
                        CreatedBy = "system"
                    };
                    
                    // Calculate line total
                    decimal lineTotal = quantity * product.BasePrice;
                    if (discountPercentage > 0)
                    {
                        lineTotal = lineTotal * (1 - (discountPercentage / 100m));
                    }
                    
                    orderItem.LineTotal = lineTotal;
                    order.Items.Add(orderItem);
                    
                    // Add to subtotal
                    subTotal += lineTotal;
                }
                
                // Calculate order totals
                order.SubTotal = subTotal;
                order.TotalAmount = subTotal + order.TaxAmount + order.ShippingAmount - order.DiscountAmount;

                // Update payment status based on order status
                if (order.Status == OrderStatus.Delivered || order.Status == OrderStatus.Completed)
                {
                    order.PaymentStatus = PaymentStatus.Received;
                    order.PaymentReceivedDate = order.DeliveredDate ?? DateTime.Now.AddDays(-random.Next(1, 5));
                    order.AmountReceived = order.TotalAmount;
                }

                orders.Add(order);
            }
            
            return orders;
        }

        private static OrderStatus GetRandomOrderStatus(Random random)
        {
            var statuses = Enum.GetValues(typeof(OrderStatus)).Cast<OrderStatus>().ToArray();
            return statuses[random.Next(statuses.Length)];
        }

        private static PaymentStatus GetRandomPaymentStatus(Random random)
        {
            var statuses = Enum.GetValues(typeof(PaymentStatus)).Cast<PaymentStatus>().ToArray();
            return statuses[random.Next(statuses.Length)];
        }
    }
}