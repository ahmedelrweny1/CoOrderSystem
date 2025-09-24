using Microsoft.EntityFrameworkCore;
using CoOrderSystem.Core.Entities;

namespace CoOrderSystem.API.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<ExternalSystem> ExternalSystems { get; set; }
        public DbSet<ExternalOrder> ExternalOrders { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Warehouse> Warehouses { get; set; }
        public DbSet<Inventory> Inventories { get; set; }
        public DbSet<InventoryMovement> InventoryMovements { get; set; }
        public DbSet<ShippingProvider> ShippingProviders { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Order-Customer relationship
            modelBuilder.Entity<Order>()
                .HasOne(o => o.Customer)
                .WithMany(c => c.Orders)
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure Order-ShippingProvider relationship
            modelBuilder.Entity<Order>()
                .HasOne(o => o.ShippingProvider)
                .WithMany(sp => sp.Orders)
                .HasForeignKey(o => o.ShippingProviderId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            // Configure OrderItem-Order relationship
            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure OrderItem-Product relationship
            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.Product)
                .WithMany(p => p.OrderItems)
                .HasForeignKey(oi => oi.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
                
            // Configure ExternalOrder-ExternalSystem relationship
            modelBuilder.Entity<ExternalOrder>()
                .HasOne(eo => eo.ExternalSystem)
                .WithMany(es => es.ExternalOrders)
                .HasForeignKey(eo => eo.ExternalSystemId)
                .OnDelete(DeleteBehavior.Restrict);
                
            // Configure ExternalOrder-Order relationship (one-to-one, optional)
            modelBuilder.Entity<ExternalOrder>()
                .HasOne< Order >()
                .WithOne(o => o.ExternalOrder)
                .HasForeignKey<Order>(o => o.ExternalOrderId)
                .OnDelete(DeleteBehavior.SetNull);

            // Unique indexes
            modelBuilder.Entity<Product>()
                .HasIndex(p => p.SKU)
                .IsUnique();

            modelBuilder.Entity<Customer>()
                .HasIndex(c => c.Phone)
                .IsUnique();

            modelBuilder.Entity<ExternalOrder>()
                .HasIndex(eo => new { eo.ExternalSystemId, eo.ExternalOrderKey })
                .IsUnique();
            
            // Configure Inventory relationships
            modelBuilder.Entity<Inventory>()
                .HasOne(i => i.Product)
                .WithMany(p => p.Inventories)
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
                
            modelBuilder.Entity<Inventory>()
                .HasOne(i => i.Warehouse)
                .WithMany(w => w.Inventories)
                .HasForeignKey(i => i.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);
                
            // Configure InventoryMovement relationships
            modelBuilder.Entity<InventoryMovement>()
                .HasOne(im => im.Product)
                .WithMany(p => p.InventoryMovements)
                .HasForeignKey(im => im.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
                
            modelBuilder.Entity<InventoryMovement>()
                .HasOne(im => im.Warehouse)
                .WithMany(w => w.InventoryMovements)
                .HasForeignKey(im => im.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);
                
            modelBuilder.Entity<InventoryMovement>()
                .HasOne(im => im.DestinationWarehouse)
                .WithMany()
                .HasForeignKey(im => im.DestinationWarehouseId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);
                
            modelBuilder.Entity<InventoryMovement>()
                .HasOne(im => im.Order)
                .WithMany()
                .HasForeignKey(im => im.OrderId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);
                
            // Configure User entity
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();
                
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();
                
            // Configure complex types for Money values
            modelBuilder.Entity<Product>()
                .Property(p => p.BasePrice)
                .HasColumnType("decimal(18,2)")
                .IsRequired();
                
            modelBuilder.Entity<Product>()
                .Property(p => p.CostPrice)
                .HasColumnType("decimal(18,2)")
                .IsRequired();
                
            modelBuilder.Entity<Order>()
                .Property(o => o.SubTotal)
                .HasColumnType("decimal(18,2)")
                .IsRequired();
                
            modelBuilder.Entity<Order>()
                .Property(o => o.TotalAmount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();
                
            modelBuilder.Entity<OrderItem>()
                .Property(oi => oi.UnitPrice)
                .HasColumnType("decimal(18,2)")
                .IsRequired();
                
            modelBuilder.Entity<OrderItem>()
                .Property(oi => oi.LineTotal)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            // Precision for optional decimals
            modelBuilder.Entity<OrderItem>()
                .Property(oi => oi.DiscountPercentage)
                .HasColumnType("decimal(5,2)");

            modelBuilder.Entity<Product>()
                .Property(p => p.Weight)
                .HasColumnType("decimal(18,2)");
                
            modelBuilder.Entity<ShippingProvider>()
                .Property(sp => sp.BaseFee)
                .HasColumnType("decimal(18,2)")
                .IsRequired();
                
            modelBuilder.Entity<ShippingProvider>()
                .Property(sp => sp.RatePerKg)
                .HasColumnType("decimal(18,2)")
                .IsRequired();
        }
    }
}