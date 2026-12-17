using Inventory.Domain.Common;
using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Entities;

/// <summary>
/// Main inventory item.
/// OOP - Encapsulation: QuantityInStock has a private setter. The ONLY way to change stock
/// is through IncreaseStock / DecreaseStock, so we can never end up with negative stock
/// from some random controller doing product.Quantity -= 5.
/// </summary>
public class Product : BaseEntity, ISoftDeletable
{
    public string Sku { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    public decimal UnitPrice { get; private set; }   // selling price
    public decimal CostPrice { get; private set; }   // what we pay the supplier

    public int QuantityInStock { get; private set; }
    public int ReorderLevel { get; private set; }

    public int CategoryId { get; private set; }
    public Category? Category { get; private set; }

    public int? SupplierId { get; private set; }
    public Supplier? Supplier { get; private set; }

    public bool IsDeleted { get; private set; }

    // used by EF for optimistic concurrency - two staff members updating stock at the same time
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private Product() { }

    public Product(string sku, string name, string? description, decimal unitPrice, decimal costPrice,
                   int reorderLevel, int categoryId, int? supplierId, int openingStock = 0)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("SKU is required.");
        if (openingStock < 0)
            throw new DomainException("Opening stock cannot be negative.");

        Sku = sku.Trim().ToUpperInvariant();
        QuantityInStock = openingStock;
        UpdateDetails(name, description, unitPrice, costPrice, reorderLevel, categoryId, supplierId);
    }

    public void UpdateDetails(string name, string? description, decimal unitPrice, decimal costPrice,
                              int reorderLevel, int categoryId, int? supplierId)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Product name is required.");
        if (unitPrice < 0 || costPrice < 0)
            throw new DomainException("Prices cannot be negative.");
        if (reorderLevel < 0)
            throw new DomainException("Reorder level cannot be negative.");

        Name = name.Trim();
        Description = description?.Trim();
        UnitPrice = unitPrice;
        CostPrice = costPrice;
        ReorderLevel = reorderLevel;
        CategoryId = categoryId;
        SupplierId = supplierId;
    }

    public void IncreaseStock(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Quantity must be greater than zero.");

        QuantityInStock += quantity;
    }

    public void DecreaseStock(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Quantity must be greater than zero.");
        if (quantity > QuantityInStock)
            throw new DomainException($"Not enough stock for '{Name}'. Available: {QuantityInStock}, requested: {quantity}.");

        QuantityInStock -= quantity;
    }

    // low stock alert = we're at or below the reorder level
    public bool IsLowStock => QuantityInStock <= ReorderLevel;

    public void SoftDelete() => IsDeleted = true;
}
