using System.ComponentModel.DataAnnotations;
using Inventory.Application.Common.Models;

namespace Inventory.Application.DTOs.Products;

public record ProductDto(
    int Id,
    string Sku,
    string Name,
    string? Description,
    decimal UnitPrice,
    decimal CostPrice,
    int QuantityInStock,
    int ReorderLevel,
    bool IsLowStock,
    int CategoryId,
    string? CategoryName,
    int? SupplierId,
    string? SupplierName,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

/// <summary>
/// Shared fields for create + update.
/// OOP - Inheritance: CreateProductRequest just adds the SKU and opening stock on top.
/// </summary>
public class UpdateProductRequest
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(0, 10_000_000)]
    public decimal UnitPrice { get; set; }

    [Range(0, 10_000_000)]
    public decimal CostPrice { get; set; }

    [Range(0, 1_000_000)]
    public int ReorderLevel { get; set; } = 10;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a category.")]
    public int CategoryId { get; set; }

    public int? SupplierId { get; set; }
}

public class CreateProductRequest : UpdateProductRequest
{
    [Required, StringLength(50, MinimumLength = 2)]
    [RegularExpression("^[A-Za-z0-9-_]+$", ErrorMessage = "SKU can only contain letters, numbers, - and _")]
    public string Sku { get; set; } = string.Empty;

    [Range(0, 1_000_000)]
    public int OpeningStock { get; set; }
}

/// <summary>Manual stock correction, e.g. after a stock count or damaged goods.</summary>
public class StockAdjustmentRequest
{
    // positive adds stock, negative removes it
    [Range(-1_000_000, 1_000_000)]
    public int QuantityChange { get; set; }

    [Required, StringLength(300, MinimumLength = 3)]
    public string Reason { get; set; } = string.Empty;
}

public record StockMovementDto(
    int Id,
    string Type,
    int QuantityChange,
    int QuantityAfter,
    string? Reference,
    string? Note,
    DateTime CreatedAt);

public class ProductQueryParams : PagingParams
{
    public int? CategoryId { get; set; }
    public int? SupplierId { get; set; }
    public bool LowStockOnly { get; set; }

    // name | sku | stock | price  (anything else -> name)
    public string? SortBy { get; set; }
    public bool Descending { get; set; }
}
