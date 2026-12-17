using Inventory.Domain.Common;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Entities;

/// <summary>
/// Order we send to a supplier. When it's received (Complete), stock goes UP.
/// OOP - Inheritance: gets status flow, totals and line handling from Order&lt;T&gt;.
/// OOP - Polymorphism: overrides ApplyStockChange to increase stock.
/// </summary>
public class PurchaseOrder : Order<PurchaseOrderItem>
{
    public int SupplierId { get; private set; }
    public Supplier? Supplier { get; private set; }
    public DateTime? ExpectedDeliveryDate { get; private set; }

    protected override string NumberPrefix => "PO";

    private PurchaseOrder() { }

    public PurchaseOrder(int supplierId, DateTime? expectedDeliveryDate, string? notes = null)
    {
        if (supplierId <= 0)
            throw new DomainException("A supplier must be selected.");

        SupplierId = supplierId;
        ExpectedDeliveryDate = expectedDeliveryDate;
        SetNotes(notes);
        GenerateOrderNumber();
    }

    public void AddItem(int productId, int quantity, decimal unitCost)
        => AddLineInternal(new PurchaseOrderItem(productId, quantity, unitCost));

    public void UpdateHeader(int supplierId, DateTime? expectedDeliveryDate, string? notes)
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Only draft purchase orders can be edited.");

        SupplierId = supplierId;
        ExpectedDeliveryDate = expectedDeliveryDate;
        SetNotes(notes);
    }

    protected override StockMovement ApplyStockChange(PurchaseOrderItem line)
    {
        line.Product!.IncreaseStock(line.Quantity);

        return new StockMovement(line.ProductId, StockMovementType.PurchaseReceived,
            line.Quantity, line.Product.QuantityInStock, OrderNumber);
    }
}

public class PurchaseOrderItem : OrderLine
{
    public int PurchaseOrderId { get; private set; }

    private PurchaseOrderItem() { }

    internal PurchaseOrderItem(int productId, int quantity, decimal unitCost)
        : base(productId, quantity, unitCost) { }
}
