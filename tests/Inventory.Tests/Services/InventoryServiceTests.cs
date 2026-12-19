using Inventory.Application.Common.Exceptions;
using Inventory.Application.DTOs.Orders;
using Inventory.Application.DTOs.Products;
using Inventory.Domain.Exceptions;

namespace Inventory.Tests.Services;

public class InventoryServiceTests : ServiceTestBase
{
    [Fact]
    public async Task Create_product_records_opening_stock_movement()
    {
        var (_, _, product) = await SeedProductAsync(openingStock: 10);

        Assert.Equal("KB-100", product.Sku);
        Assert.NotNull(product.CategoryName);

        var history = await Products.GetStockHistoryAsync(product.Id);
        var movement = Assert.Single(history);
        Assert.Equal(10, movement.QuantityChange);
        Assert.Equal("Opening stock", movement.Note);
    }

    [Fact]
    public async Task Duplicate_sku_is_rejected()
    {
        var (categoryId, _, _) = await SeedProductAsync("DUP-1");

        await Assert.ThrowsAsync<ConflictException>(() => Products.CreateAsync(new CreateProductRequest
        {
            Sku = "dup-1",   // different case, should still clash
            Name = "Another",
            CategoryId = categoryId
        }));
    }

    [Fact]
    public async Task Category_with_products_cannot_be_deleted()
    {
        var (categoryId, _, product) = await SeedProductAsync();

        // even after the product is soft deleted, it still points at the category
        await Products.DeleteAsync(product.Id);

        await Assert.ThrowsAsync<ConflictException>(() => Categories.DeleteAsync(categoryId));
    }

    [Fact]
    public async Task Receiving_purchase_order_increases_stock()
    {
        var (_, supplierId, product) = await SeedProductAsync(openingStock: 2);

        var po = await PurchaseOrders.CreateAsync(new SavePurchaseOrderRequest
        {
            SupplierId = supplierId,
            Items = { new OrderItemRequest { ProductId = product.Id, Quantity = 20 } }
        });

        Assert.Equal("Draft", po.Status);
        Assert.Equal(30m, po.Items.Single().UnitPrice);   // defaults to cost price
        Assert.Equal(600m, po.TotalAmount);

        await PurchaseOrders.SubmitAsync(po.Id);
        var received = await PurchaseOrders.CompleteAsync(po.Id);

        Assert.Equal("Completed", received.Status);
        Assert.Equal(22, (await Products.GetByIdAsync(product.Id)).QuantityInStock);

        var history = await Products.GetStockHistoryAsync(product.Id);
        Assert.Contains(history, m => m.Reference == po.OrderNumber && m.QuantityChange == 20);
    }

    [Fact]
    public async Task Sales_order_with_too_little_stock_cannot_be_submitted()
    {
        var (_, _, product) = await SeedProductAsync(openingStock: 3);

        var so = await SalesOrders.CreateAsync(new SaveSalesOrderRequest
        {
            CustomerName = "Hamza Electronics",
            Items = { new OrderItemRequest { ProductId = product.Id, Quantity = 5 } }
        });

        var ex = await Assert.ThrowsAsync<DomainException>(() => SalesOrders.SubmitAsync(so.Id));
        Assert.Contains("need 5, have 3", ex.Message);
    }

    [Fact]
    public async Task Shipping_sales_order_decreases_stock_and_flags_low_stock()
    {
        var (_, _, product) = await SeedProductAsync(openingStock: 10, reorderLevel: 5);

        var so = await SalesOrders.CreateAsync(new SaveSalesOrderRequest
        {
            CustomerName = "Hamza Electronics",
            Items = { new OrderItemRequest { ProductId = product.Id, Quantity = 6 } }
        });
        Assert.Equal(50m, so.Items.Single().UnitPrice);   // defaults to selling price

        await SalesOrders.SubmitAsync(so.Id);
        await SalesOrders.CompleteAsync(so.Id);

        var updated = await Products.GetByIdAsync(product.Id);
        Assert.Equal(4, updated.QuantityInStock);
        Assert.True(updated.IsLowStock);

        var lowStock = await Products.GetLowStockAsync();
        Assert.Contains(lowStock, p => p.Id == product.Id);
    }

    [Fact]
    public async Task Updating_draft_order_replaces_items()
    {
        var (_, _, p1) = await SeedProductAsync("A-1");
        var (_, _, p2) = await SeedProductAsync("B-2");

        var so = await SalesOrders.CreateAsync(new SaveSalesOrderRequest
        {
            CustomerName = "Customer",
            Items = { new OrderItemRequest { ProductId = p1.Id, Quantity = 1 } }
        });

        var updated = await SalesOrders.UpdateAsync(so.Id, new SaveSalesOrderRequest
        {
            CustomerName = "Customer Renamed",
            Items = { new OrderItemRequest { ProductId = p2.Id, Quantity = 2, UnitPrice = 45m } }
        });

        var line = Assert.Single(updated.Items);
        Assert.Equal(p2.Id, line.ProductId);
        Assert.Equal(90m, updated.TotalAmount);
        Assert.Equal("Customer Renamed", updated.CustomerName);
    }

    [Fact]
    public async Task Only_draft_orders_can_be_deleted()
    {
        var (_, supplierId, product) = await SeedProductAsync();
        var po = await PurchaseOrders.CreateAsync(new SavePurchaseOrderRequest
        {
            SupplierId = supplierId,
            Items = { new OrderItemRequest { ProductId = product.Id, Quantity = 1 } }
        });
        await PurchaseOrders.SubmitAsync(po.Id);

        await Assert.ThrowsAsync<ConflictException>(() => PurchaseOrders.DeleteDraftAsync(po.Id));
    }

    [Fact]
    public async Task Manual_adjustment_cannot_go_negative()
    {
        var (_, _, product) = await SeedProductAsync(openingStock: 2);

        await Assert.ThrowsAsync<DomainException>(() => Products.AdjustStockAsync(product.Id,
            new StockAdjustmentRequest { QuantityChange = -5, Reason = "damaged" }));
    }

    [Fact]
    public async Task Product_search_filters_and_pages()
    {
        await SeedProductAsync("S-1", openingStock: 1);
        await SeedProductAsync("S-2", openingStock: 100);
        await SeedProductAsync("X-3", openingStock: 100);

        var lowOnly = await Products.SearchAsync(new ProductQueryParams { LowStockOnly = true });
        Assert.Equal(1, lowOnly.TotalCount);

        var paged = await Products.SearchAsync(new ProductQueryParams { Search = "S-", PageSize = 1 });
        Assert.Equal(2, paged.TotalCount);
        Assert.Equal(2, paged.TotalPages);
        Assert.Single(paged.Items);
    }

    [Fact]
    public async Task Missing_product_throws_not_found()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => Products.GetByIdAsync(999));
    }
}
