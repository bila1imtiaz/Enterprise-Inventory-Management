using Inventory.Domain.Common;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

/// <summary>
/// History log of every stock change. Handy for the "why is this number wrong" questions
/// that come up in every inventory system sooner or later.
/// </summary>
public class StockMovement : BaseEntity
{
    public int ProductId { get; private set; }
    public Product? Product { get; private set; }

    public StockMovementType Type { get; private set; }

    // positive = stock in, negative = stock out
    public int QuantityChange { get; private set; }
    public int QuantityAfter { get; private set; }

    public string? Reference { get; private set; }   // e.g. PO-20250101-0001
    public string? Note { get; private set; }

    private StockMovement() { }

    public StockMovement(int productId, StockMovementType type, int quantityChange, int quantityAfter,
                         string? reference = null, string? note = null)
    {
        ProductId = productId;
        Type = type;
        QuantityChange = quantityChange;
        QuantityAfter = quantityAfter;
        Reference = reference;
        Note = note;
    }
}
