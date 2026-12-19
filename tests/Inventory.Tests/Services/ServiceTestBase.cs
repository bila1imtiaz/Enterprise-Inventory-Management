using Inventory.Application.DTOs.Catalog;
using Inventory.Application.DTOs.Products;
using Inventory.Application.Services;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Tests.Services;

/// <summary>
/// Spins up an in-memory SQLite db per test class so the real repositories + unit of work
/// get exercised (not just mocks). SQLite isn't SQL Server but it's close enough for this.
/// </summary>
public abstract class ServiceTestBase : IDisposable
{
    private readonly SqliteConnection _connection;
    protected readonly InventoryDbContext Db;
    protected readonly UnitOfWork Uow;

    protected readonly CategoryService Categories;
    protected readonly SupplierService Suppliers;
    protected readonly ProductService Products;
    protected readonly PurchaseOrderService PurchaseOrders;
    protected readonly SalesOrderService SalesOrders;

    protected ServiceTestBase()
    {
        // in-memory sqlite only lives as long as the connection is open
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<InventoryDbContext>().UseSqlite(_connection).Options;
        Db = new SqliteTestDbContext(options);
        Db.Database.EnsureCreated();

        Uow = new UnitOfWork(Db);
        Categories = new CategoryService(Uow);
        Suppliers = new SupplierService(Uow);
        Products = new ProductService(Uow);
        PurchaseOrders = new PurchaseOrderService(Uow);
        SalesOrders = new SalesOrderService(Uow);
    }

    // quick way to get a category + supplier + product in the db
    protected async Task<(int CategoryId, int SupplierId, ProductDto Product)> SeedProductAsync(
        string sku = "KB-100", int openingStock = 10, int reorderLevel = 5)
    {
        var category = await Categories.CreateAsync(new SaveCategoryRequest { Name = "Cat " + sku });
        var supplier = await Suppliers.CreateAsync(new SaveSupplierRequest { Name = "Supplier " + sku });

        var product = await Products.CreateAsync(new CreateProductRequest
        {
            Sku = sku,
            Name = "Keyboard " + sku,
            UnitPrice = 50m,
            CostPrice = 30m,
            ReorderLevel = reorderLevel,
            CategoryId = category.Id,
            SupplierId = supplier.Id,
            OpeningStock = openingStock
        });

        return (category.Id, supplier.Id, product);
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
        GC.SuppressFinalize(this);
    }
}
