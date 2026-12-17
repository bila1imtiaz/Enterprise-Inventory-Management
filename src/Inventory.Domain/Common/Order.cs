using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Common;

/// <summary>
/// Base class for both PurchaseOrder and SalesOrder.
///
/// OOP concepts used here:
///  - Abstraction: the class is abstract, you can only create a PurchaseOrder or a SalesOrder.
///  - Generics: TLine lets each order type keep its own strongly-typed line items.
///  - Encapsulation: the lines list is private, outside code only sees a read-only view
///    and has to go through AddLine/RemoveLine (so the total is always in sync).
///  - Polymorphism (Template Method pattern): Complete() is the same flow for every order,
///    but each subclass decides what "apply stock" means by overriding ApplyStockChange().
///    Purchase order -> adds stock, Sales order -> removes stock.
/// </summary>
public abstract class Order<TLine> : BaseEntity where TLine : OrderLine
{
    public string OrderNumber { get; protected set; } = string.Empty;
    public DateTime OrderDate { get; protected set; } = DateTime.UtcNow;
    public OrderStatus Status { get; protected set; } = OrderStatus.Draft;
    public string? Notes { get; protected set; }
    public decimal TotalAmount { get; protected set; }
    public DateTime? CompletedAt { get; protected set; }

    protected readonly List<TLine> _lines = new();
    public IReadOnlyCollection<TLine> Lines => _lines;

    // each order type has its own prefix, e.g. "PO" or "SO"
    protected abstract string NumberPrefix { get; }

    // the bit that's different between order types - subclasses must implement it
    protected abstract StockMovement ApplyStockChange(TLine line);

    protected void GenerateOrderNumber()
    {
        // PO-20250114-4821 style, good enough for a single-instance app
        OrderNumber = $"{NumberPrefix}-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
    }

    public void SetNotes(string? notes) => Notes = notes?.Trim();

    protected void AddLineInternal(TLine line)
    {
        EnsureEditable();

        // same product twice? just bump the quantity on the existing line
        var existing = _lines.FirstOrDefault(l => l.ProductId == line.ProductId);
        if (existing != null)
            existing.SetQuantity(existing.Quantity + line.Quantity);
        else
            _lines.Add(line);

        RecalculateTotal();
    }

    public void RemoveLine(int productId)
    {
        EnsureEditable();
        _lines.RemoveAll(l => l.ProductId == productId);
        RecalculateTotal();
    }

    public void ClearLines()
    {
        EnsureEditable();
        _lines.Clear();
        RecalculateTotal();
    }

    public void Submit()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Only draft orders can be submitted.");
        if (_lines.Count == 0)
            throw new DomainException("Cannot submit an order with no items.");

        Status = OrderStatus.Submitted;
    }

    /// <summary>
    /// Template method - fixed steps, the stock part is delegated to the subclass.
    /// Product navigation on every line must be loaded before calling this.
    /// </summary>
    public IReadOnlyList<StockMovement> Complete()
    {
        if (Status != OrderStatus.Submitted)
            throw new DomainException("Only submitted orders can be completed.");

        var movements = new List<StockMovement>();
        foreach (var line in _lines)
        {
            if (line.Product is null)
                throw new InvalidOperationException("Products must be loaded before completing an order.");

            movements.Add(ApplyStockChange(line));   // <- polymorphic call
        }

        Status = OrderStatus.Completed;
        CompletedAt = DateTime.UtcNow;
        return movements;
    }

    public virtual void Cancel()
    {
        if (Status == OrderStatus.Completed)
            throw new DomainException("A completed order cannot be cancelled.");
        if (Status == OrderStatus.Cancelled)
            throw new DomainException("Order is already cancelled.");

        Status = OrderStatus.Cancelled;
    }

    protected void RecalculateTotal() => TotalAmount = _lines.Sum(l => l.LineTotal);

    private void EnsureEditable()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Items can only be changed while the order is in Draft.");
    }
}
