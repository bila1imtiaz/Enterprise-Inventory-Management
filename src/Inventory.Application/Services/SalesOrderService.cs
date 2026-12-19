using Inventory.Application.Common.Interfaces;
using Inventory.Application.Common.Models;
using Inventory.Application.DTOs.Orders;
using Inventory.Application.Mappings;
using Inventory.Application.Services.Interfaces;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;

namespace Inventory.Application.Services;

/// <summary>
/// Customer orders. Same workflow as purchase orders (inherited), but:
///  - default price is the selling price
///  - we check there's enough stock before letting the order be submitted
/// </summary>
public class SalesOrderService
    : OrderServiceBase<SalesOrder, SalesOrderItem, SalesOrderDto>, ISalesOrderService
{
    public SalesOrderService(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    protected override IOrderRepository<SalesOrder> Orders => Uow.SalesOrders;
    protected override SalesOrderDto ToDto(SalesOrder order) => order.ToDto();
    protected override decimal DefaultUnitPrice(Product product) => product.UnitPrice;   // we SELL at unit price

    protected override void AddItem(SalesOrder order, int productId, int quantity, decimal unitPrice)
        => order.AddItem(productId, quantity, unitPrice);

    /// <summary>
    /// OOP - Polymorphism (overriding a virtual hook): POs don't care about stock when submitting,
    /// SOs do. Better to tell the user now than fail later when the warehouse tries to ship it.
    /// Stock is checked again on ship (Product.DecreaseStock) since it can change in between.
    /// </summary>
    protected override Task BeforeSubmitAsync(SalesOrder order, CancellationToken ct)
    {
        var shortages = order.Lines
            .Where(l => l.Product != null && l.Product.QuantityInStock < l.Quantity)
            .Select(l => $"{l.Product!.Name} (need {l.Quantity}, have {l.Product.QuantityInStock})")
            .ToList();

        if (shortages.Count > 0)
            throw new DomainException("Not enough stock for: " + string.Join(", ", shortages));

        return Task.CompletedTask;
    }

    public async Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderQueryParams query, CancellationToken ct = default)
        => (await Uow.SalesOrders.SearchAsync(query, ct)).Map(so => so.ToSummary());

    public async Task<SalesOrderDto> CreateAsync(SaveSalesOrderRequest r, CancellationToken ct = default)
    {
        var order = new SalesOrder(r.CustomerName, r.CustomerEmail, r.ShippingAddress, r.Notes);
        await AddItemsAsync(order, r.Items, ct);

        await Uow.SalesOrders.AddAsync(order, ct);
        await Uow.SaveChangesAsync(ct);

        return await GetByIdAsync(order.Id, ct);
    }

    public async Task<SalesOrderDto> UpdateAsync(int id, SaveSalesOrderRequest r, CancellationToken ct = default)
    {
        var order = await LoadAsync(id, ct);

        order.SetCustomer(r.CustomerName, r.CustomerEmail, r.ShippingAddress);
        order.SetNotes(r.Notes);
        order.ClearLines();   // throws if the order isn't a draft anymore
        await AddItemsAsync(order, r.Items, ct);

        await Uow.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }
}
