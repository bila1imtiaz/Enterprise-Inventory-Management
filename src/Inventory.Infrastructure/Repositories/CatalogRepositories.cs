using Inventory.Application.Common.Interfaces;
using Inventory.Application.Common.Models;
using Inventory.Application.DTOs.Products;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

public class CategoryRepository : Repository<Category>, ICategoryRepository
{
    public CategoryRepository(InventoryDbContext context) : base(context) { }

    public async Task<IReadOnlyList<(Category Category, int ProductCount)>> GetAllWithProductCountAsync(CancellationToken ct = default)
    {
        // single query, the count is done in SQL (and respects the soft delete filter on products)
        var rows = await DbSet
            .OrderBy(c => c.Name)
            .Select(c => new { Category = c, Count = c.Products.Count() })
            .ToListAsync(ct);

        return rows.Select(r => (r.Category, r.Count)).ToList();
    }
}

public class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(InventoryDbContext context) : base(context) { }

    // OOP - Polymorphism (method overriding): products always need their category/supplier names
    public override async Task<Product?> GetByIdAsync(int id, CancellationToken ct = default)
        => await WithDetails().FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<Product?> GetBySkuAsync(string sku, CancellationToken ct = default)
    {
        var normalized = sku.Trim().ToUpperInvariant();
        // IgnoreQueryFilters - a deleted product still "owns" its SKU, we don't want duplicates
        return DbSet.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.Sku == normalized, ct);
    }

    public async Task<IReadOnlyList<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var idList = ids.Distinct().ToList();
        return await DbSet.Where(p => idList.Contains(p.Id)).ToListAsync(ct);
    }

    public async Task<PagedResult<Product>> SearchAsync(ProductQueryParams q, CancellationToken ct = default)
    {
        var query = WithDetails().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            query = query.Where(p => p.Name.Contains(term) || p.Sku.Contains(term));
        }
        if (q.CategoryId.HasValue)
            query = query.Where(p => p.CategoryId == q.CategoryId);
        if (q.SupplierId.HasValue)
            query = query.Where(p => p.SupplierId == q.SupplierId);
        if (q.LowStockOnly)
            query = query.Where(p => p.QuantityInStock <= p.ReorderLevel);

        query = (q.SortBy?.ToLowerInvariant()) switch
        {
            "sku"   => q.Descending ? query.OrderByDescending(p => p.Sku) : query.OrderBy(p => p.Sku),
            "stock" => q.Descending ? query.OrderByDescending(p => p.QuantityInStock) : query.OrderBy(p => p.QuantityInStock),
            "price" => q.Descending ? query.OrderByDescending(p => p.UnitPrice) : query.OrderBy(p => p.UnitPrice),
            _       => q.Descending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
        };

        var (items, total) = await PageAsync(query, q.Page, q.PageSize, ct);
        return new PagedResult<Product>(items, total, q.Page, q.PageSize);
    }

    public async Task<IReadOnlyList<Product>> GetLowStockAsync(CancellationToken ct = default)
        => await WithDetails()
            .AsNoTracking()
            .Where(p => p.QuantityInStock <= p.ReorderLevel)
            .OrderBy(p => p.QuantityInStock)
            .ToListAsync(ct);

    public Task<bool> IsCategoryInUseAsync(int categoryId, CancellationToken ct = default)
        => DbSet.IgnoreQueryFilters().AnyAsync(p => p.CategoryId == categoryId, ct);

    private IQueryable<Product> WithDetails()
        => DbSet.Include(p => p.Category).Include(p => p.Supplier);
}

public class StockMovementRepository : Repository<StockMovement>, IStockMovementRepository
{
    public StockMovementRepository(InventoryDbContext context) : base(context) { }

    public async Task<IReadOnlyList<StockMovement>> GetForProductAsync(int productId, int take = 50, CancellationToken ct = default)
        => await DbSet.AsNoTracking()
            .Where(m => m.ProductId == productId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(take)
            .ToListAsync(ct);
}
