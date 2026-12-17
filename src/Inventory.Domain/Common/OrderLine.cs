using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Common;

/// <summary>
/// Shared shape for a line on any order (purchase or sales).
/// OOP - Abstraction + Inheritance: PurchaseOrderItem and SalesOrderItem both extend this,
/// so the quantity/price validation is written once instead of copy-pasted.
/// </summary>
public abstract class OrderLine : BaseEntity
{
    public int ProductId { get; protected set; }
    public Product? Product { get; protected set; }

    public int Quantity { get; protected set; }
    public decimal UnitPrice { get; protected set; }

    // calculated, not stored in the db (ignored in the EF config)
    public decimal LineTotal => Quantity * UnitPrice;

    protected OrderLine() { }

    protected OrderLine(int productId, int quantity, decimal unitPrice)
    {
        ProductId = productId;
        SetQuantity(quantity);
        SetUnitPrice(unitPrice);
    }

    public void SetQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Line quantity must be greater than zero.");
        Quantity = quantity;
    }

    public void SetUnitPrice(decimal unitPrice)
    {
        if (unitPrice < 0)
            throw new DomainException("Unit price cannot be negative.");
        UnitPrice = unitPrice;
    }
}
