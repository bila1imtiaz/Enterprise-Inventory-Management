using Inventory.Application.Common.Models;
using Inventory.Application.DTOs.Orders;
using Inventory.Application.DTOs.Products;
using Inventory.Domain.Common;
using Inventory.Domain.Entities;

namespace Inventory.Application.Common.Interfaces;

// Repositories that need more than basic CRUD get their own interface.
// OOP - Interface inheritance: they all extend IRepository<T> so the basic methods come for free.

public interface ICategoryRepository : IRepository<Category>
{
    Task<IReadOnlyList<(Category Category, int ProductCount)>> GetAllWithProductCountAsync(CancellationToken ct = default);
}

public interface IProductRepository : IRepository<Product>
{
    Task<Product?> GetBySkuAsync(string sku, CancellationToken ct = default);

    Task<IReadOnlyList<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken ct = default);

    Task<PagedResult<Product>> SearchAsync(ProductQueryParams query, CancellationToken ct = default);

    Task<IReadOnlyList<Product>> GetLowStockAsync(CancellationToken ct = default);

    // includes soft deleted products, they still hold a FK to the category
    Task<bool> IsCategoryInUseAsync(int categoryId, CancellationToken ct = default);
}

public interface IStockMovementRepository : IRepository<StockMovement>
{
    Task<IReadOnlyList<StockMovement>> GetForProductAsync(int productId, int take = 50, CancellationToken ct = default);
}

/// <summary>
/// Same contract for purchase orders and sales orders.
/// OOP - Generics + Polymorphism: OrderServiceBase works against this, no matter which order type it is.
/// </summary>
public interface IOrderRepository<TOrder> : IRepository<TOrder> where TOrder : BaseEntity
{
    // loads lines + products (+ supplier for POs), including soft deleted products
    Task<TOrder?> GetWithDetailsAsync(int id, CancellationToken ct = default);

    Task<PagedResult<TOrder>> SearchAsync(OrderQueryParams query, CancellationToken ct = default);
}
