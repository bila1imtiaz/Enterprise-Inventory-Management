using Inventory.Application.Common.Exceptions;
using Inventory.Application.Common.Interfaces;
using Inventory.Application.Common.Models;
using Inventory.Application.DTOs.Products;
using Inventory.Application.Mappings;
using Inventory.Application.Services.Interfaces;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Application.Services;

public class ProductService : BaseService, IProductService
{
    public ProductService(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    public async Task<PagedResult<ProductDto>> SearchAsync(ProductQueryParams query, CancellationToken ct = default)
    {
        var page = await Uow.Products.SearchAsync(query, ct);
        return page.Map(p => p.ToDto());
    }

    public async Task<ProductDto> GetByIdAsync(int id, CancellationToken ct = default)
        => EnsureFound(await Uow.Products.GetByIdAsync(id, ct), id).ToDto();

    public async Task<IReadOnlyList<ProductDto>> GetLowStockAsync(CancellationToken ct = default)
    {
        var products = await Uow.Products.GetLowStockAsync(ct);
        return products.Select(p => p.ToDto()).ToList();
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest r, CancellationToken ct = default)
    {
        if (await Uow.Products.GetBySkuAsync(r.Sku, ct) != null)
            throw new ConflictException($"SKU '{r.Sku.ToUpperInvariant()}' is already in use.");

        await ValidateReferencesAsync(r.CategoryId, r.SupplierId, ct);

        var product = new Product(r.Sku, r.Name, r.Description, r.UnitPrice, r.CostPrice,
                                  r.ReorderLevel, r.CategoryId, r.SupplierId, r.OpeningStock);

        // two saves (need the product id for the movement row) -> wrap them in a transaction
        await Uow.ExecuteInTransactionAsync(async () =>
        {
            await Uow.Products.AddAsync(product, ct);
            await Uow.SaveChangesAsync(ct);

            if (r.OpeningStock > 0)
            {
                await Uow.StockMovements.AddAsync(new StockMovement(product.Id, StockMovementType.ManualAdjustment,
                    r.OpeningStock, product.QuantityInStock, note: "Opening stock"), ct);
                await Uow.SaveChangesAsync(ct);
            }
        }, ct);

        return await GetByIdAsync(product.Id, ct);
    }

    public async Task<ProductDto> UpdateAsync(int id, UpdateProductRequest r, CancellationToken ct = default)
    {
        var product = EnsureFound(await Uow.Products.GetByIdAsync(id, ct), id);
        await ValidateReferencesAsync(r.CategoryId, r.SupplierId, ct);

        product.UpdateDetails(r.Name, r.Description, r.UnitPrice, r.CostPrice,
                              r.ReorderLevel, r.CategoryId, r.SupplierId);
        await Uow.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var product = EnsureFound(await Uow.Products.GetByIdAsync(id, ct), id);
        product.SoftDelete();
        await Uow.SaveChangesAsync(ct);
    }

    public async Task<ProductDto> AdjustStockAsync(int id, StockAdjustmentRequest r, CancellationToken ct = default)
    {
        if (r.QuantityChange == 0)
            throw new DomainException("Quantity change can't be zero.");

        var product = EnsureFound(await Uow.Products.GetByIdAsync(id, ct), id);

        // Encapsulation in action - we can't just set QuantityInStock, we have to ask the product
        if (r.QuantityChange > 0)
            product.IncreaseStock(r.QuantityChange);
        else
            product.DecreaseStock(Math.Abs(r.QuantityChange));

        await Uow.StockMovements.AddAsync(new StockMovement(product.Id, StockMovementType.ManualAdjustment,
            r.QuantityChange, product.QuantityInStock, note: r.Reason.Trim()), ct);

        await Uow.SaveChangesAsync(ct);   // product + movement saved together
        return product.ToDto();
    }

    public async Task<IReadOnlyList<StockMovementDto>> GetStockHistoryAsync(int id, CancellationToken ct = default)
    {
        EnsureFound(await Uow.Products.GetByIdAsync(id, ct), id);
        var movements = await Uow.StockMovements.GetForProductAsync(id, ct: ct);
        return movements.Select(m => m.ToDto()).ToList();
    }

    private async Task ValidateReferencesAsync(int categoryId, int? supplierId, CancellationToken ct)
    {
        if (!await Uow.Categories.AnyAsync(c => c.Id == categoryId, ct))
            throw new NotFoundException(nameof(Category), categoryId);

        if (supplierId.HasValue && !await Uow.Suppliers.AnyAsync(s => s.Id == supplierId.Value, ct))
            throw new NotFoundException(nameof(Supplier), supplierId.Value);
    }
}
