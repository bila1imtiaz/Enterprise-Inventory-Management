using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Tests.Domain;

// Plain unit tests for the business rules, no database needed.
public class OrderDomainTests
{
    [Fact]
    public void DecreaseStock_more_than_available_throws()
    {
        var product = new Product("SKU-1", "Mouse", null, 10m, 6m, 5, categoryId: 1, supplierId: null, openingStock: 3);

        var ex = Assert.Throws<DomainException>(() => product.DecreaseStock(5));
        Assert.Contains("Not enough stock", ex.Message);
        Assert.Equal(3, product.QuantityInStock);   // unchanged
    }

    [Fact]
    public void Product_is_low_stock_at_reorder_level()
    {
        var product = new Product("SKU-1", "Mouse", null, 10m, 6m, reorderLevel: 5, 1, null, openingStock: 5);
        Assert.True(product.IsLowStock);

        product.IncreaseStock(1);
        Assert.False(product.IsLowStock);
    }

    [Fact]
    public void Adding_same_product_twice_merges_the_line_and_updates_total()
    {
        var po = new PurchaseOrder(supplierId: 1, expectedDeliveryDate: null);
        po.AddItem(productId: 7, quantity: 2, unitCost: 5m);
        po.AddItem(productId: 7, quantity: 3, unitCost: 5m);

        Assert.Single(po.Lines);
        Assert.Equal(5, po.Lines.First().Quantity);
        Assert.Equal(25m, po.TotalAmount);
        Assert.StartsWith("PO-", po.OrderNumber);
    }

    [Fact]
    public void Cannot_edit_items_after_submit()
    {
        var so = new SalesOrder("Ali Traders", null, null);
        so.AddItem(1, 1, 100m);
        so.Submit();

        Assert.Throws<DomainException>(() => so.AddItem(2, 1, 50m));
    }

    [Fact]
    public void Cannot_submit_empty_order()
    {
        var so = new SalesOrder("Ali Traders", null, null);
        Assert.Throws<DomainException>(() => so.Submit());
    }

    [Fact]
    public void Cancelled_sales_order_gets_a_note()
    {
        var so = new SalesOrder("Ali Traders", null, null, notes: "urgent");
        so.Cancel();

        Assert.Equal(OrderStatus.Cancelled, so.Status);
        Assert.Contains("Cancelled on", so.Notes);
        Assert.StartsWith("urgent |", so.Notes);
    }
}
