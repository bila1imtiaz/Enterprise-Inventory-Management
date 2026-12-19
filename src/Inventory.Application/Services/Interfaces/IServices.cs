using Inventory.Application.Common.Models;
using Inventory.Application.DTOs.Catalog;
using Inventory.Application.DTOs.Orders;
using Inventory.Application.DTOs.Products;

namespace Inventory.Application.Services.Interfaces;

// Controllers depend on these interfaces, not on the concrete classes (Dependency Inversion).

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default);
    Task<CategoryDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<CategoryDto> CreateAsync(SaveCategoryRequest request, CancellationToken ct = default);
    Task<CategoryDto> UpdateAsync(int id, SaveCategoryRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface ISupplierService
{
    Task<IReadOnlyList<SupplierDto>> GetAllAsync(string? search, CancellationToken ct = default);
    Task<SupplierDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<SupplierDto> CreateAsync(SaveSupplierRequest request, CancellationToken ct = default);
    Task<SupplierDto> UpdateAsync(int id, SaveSupplierRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface IProductService
{
    Task<PagedResult<ProductDto>> SearchAsync(ProductQueryParams query, CancellationToken ct = default);
    Task<ProductDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ProductDto>> GetLowStockAsync(CancellationToken ct = default);
    Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken ct = default);
    Task<ProductDto> UpdateAsync(int id, UpdateProductRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<ProductDto> AdjustStockAsync(int id, StockAdjustmentRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<StockMovementDto>> GetStockHistoryAsync(int id, CancellationToken ct = default);
}

/// <summary>
/// The order lifecycle - identical for purchase and sales orders.
/// OOP - Generic interface: TDto is PurchaseOrderDto or SalesOrderDto.
/// </summary>
public interface IOrderWorkflowService<TDto>
{
    Task<TDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<TDto> SubmitAsync(int id, CancellationToken ct = default);
    Task<TDto> CompleteAsync(int id, CancellationToken ct = default);   // receive PO / ship SO
    Task<TDto> CancelAsync(int id, CancellationToken ct = default);
    Task DeleteDraftAsync(int id, CancellationToken ct = default);
}

public interface IPurchaseOrderService : IOrderWorkflowService<PurchaseOrderDto>
{
    Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderQueryParams query, CancellationToken ct = default);
    Task<PurchaseOrderDto> CreateAsync(SavePurchaseOrderRequest request, CancellationToken ct = default);
    Task<PurchaseOrderDto> UpdateAsync(int id, SavePurchaseOrderRequest request, CancellationToken ct = default);
}

public interface ISalesOrderService : IOrderWorkflowService<SalesOrderDto>
{
    Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderQueryParams query, CancellationToken ct = default);
    Task<SalesOrderDto> CreateAsync(SaveSalesOrderRequest request, CancellationToken ct = default);
    Task<SalesOrderDto> UpdateAsync(int id, SaveSalesOrderRequest request, CancellationToken ct = default);
}
