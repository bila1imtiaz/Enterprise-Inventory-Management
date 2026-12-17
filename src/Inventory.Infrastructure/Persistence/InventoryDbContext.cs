using System.Linq.Expressions;
using Inventory.Domain.Common;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

/// <summary>
/// EF Core context for the whole app.
/// OOP - Inheritance: extends DbContext and overrides OnModelCreating / SaveChangesAsync
/// to plug in our own behaviour (audit timestamps + soft delete filter).
/// </summary>
public class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderItem> SalesOrderItems => Set<SalesOrderItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // picks up every IEntityTypeConfiguration class in this assembly (see Configurations folder)
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InventoryDbContext).Assembly);

        // hide soft deleted rows everywhere by default. Need IgnoreQueryFilters() to see them.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
                continue;

            // builds:  e => !((ISoftDeletable)e).IsDeleted
            var param = Expression.Parameter(entityType.ClrType, "e");
            var body = Expression.Not(
                Expression.Property(Expression.Convert(param, typeof(ISoftDeletable)), nameof(ISoftDeletable.IsDeleted)));

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(body, param));
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // OOP - Polymorphism: we don't care what the actual entity type is,
        // everything is treated as a BaseEntity here
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
                entry.Entity.MarkCreated();
            else if (entry.State == EntityState.Modified)
                entry.Entity.MarkUpdated();
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
