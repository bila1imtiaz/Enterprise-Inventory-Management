using Inventory.Domain.Common;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Entities;

/// <summary>
/// Customer order. When it's shipped (Complete), stock goes DOWN.
/// Same base class as PurchaseOrder, opposite stock behaviour -> that's polymorphism.
/// </summary>
public class SalesOrder : Order<SalesOrderItem>
{
    public string CustomerName { get; private set; } = string.Empty;
    public string? CustomerEmail { get; private set; }
    public string? ShippingAddress { get; private set; }

    protected override string NumberPrefix => "SO";

    private SalesOrder() { }

    public SalesOrder(string customerName, string? customerEmail, string? shippingAddress, string? notes = null)
    {
        SetCustomer(customerName, customerEmail, shippingAddress);
        SetNotes(notes);
        GenerateOrderNumber();
    }

    public void SetCustomer(string customerName, string? customerEmail, string? shippingAddress)
    {
        if (string.IsNullOrWhiteSpace(customerName))
            throw new DomainException("Customer name is required.");

        CustomerName = customerName.Trim();
        CustomerEmail = customerEmail?.Trim().ToLowerInvariant();
        ShippingAddress = shippingAddress?.Trim();
    }

    public void AddItem(int productId, int quantity, decimal unitPrice)
        => AddLineInternal(new SalesOrderItem(productId, quantity, unitPrice));

    protected override StockMovement ApplyStockChange(SalesOrderItem line)
    {
        // DecreaseStock throws if there isn't enough, so the whole order fails safely
        line.Product!.DecreaseStock(line.Quantity);

        return new StockMovement(line.ProductId, StockMovementType.SaleShipped,
            -line.Quantity, line.Product.QuantityInStock, OrderNumber);
    }

    // OOP - Polymorphism (method overriding): run the base checks, then leave a note
    // on the order so whoever looks at it later knows when the customer cancelled
    public override void Cancel()
    {
        base.Cancel();
        var stamp = $"Cancelled on {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC";
        Notes = string.IsNullOrWhiteSpace(Notes) ? stamp : $"{Notes} | {stamp}";
    }
}

public class SalesOrderItem : OrderLine
{
    public int SalesOrderId { get; private set; }

    private SalesOrderItem() { }

    internal SalesOrderItem(int productId, int quantity, decimal unitPrice)
        : base(productId, quantity, unitPrice) { }
}
