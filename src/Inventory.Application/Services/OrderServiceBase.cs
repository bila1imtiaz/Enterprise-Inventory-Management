using Inventory.Application.Common.Exceptions;
using Inventory.Application.Common.Interfaces;
using Inventory.Application.DTOs.Orders;
using Inventory.Domain.Common;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Application.Services;

/// <summary>
/// Shared workflow for purchase orders and sales orders: load, submit, complete, cancel, delete draft,
/// plus turning request items into order lines.
///
/// OOP concepts:
///  - Abstraction: abstract class with abstract members the subclasses must provide
///    (which repository, how to map to a DTO, default price, how to add an item).
///  - Inheritance: PurchaseOrderService / SalesOrderService extend it and only write what's different.
///  - Polymorphism: BeforeSubmitAsync is virtual - SalesOrderService overrides it to check stock first.
///  - Generics: TOrder/TLine/TDto keep it all strongly typed, no casting.
/// </summary>
public abstract class OrderServiceBase<TOrder, TLine, TDto> : BaseService
    where TOrder : Order<TLine>
    where TLine : OrderLine
{
    protected OrderServiceBase(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    // ---- the bits each subclass has to fill in ----
    protected abstract IOrderRepository<TOrder> Orders { get; }
    protected abstract TDto ToDto(TOrder order);
    protected abstract decimal DefaultUnitPrice(Product product);
    protected abstract void AddItem(TOrder order, int productId, int quantity, decimal unitPrice);

    // hook - does nothing by default, subclasses can add extra checks
    protected virtual Task BeforeSubmitAsync(TOrder order, CancellationToken ct) => Task.CompletedTask;

    public async Task<TDto> GetByIdAsync(int id, CancellationToken ct = default)
        => ToDto(await LoadAsync(id, ct));

    public async Task<TDto> SubmitAsync(int id, CancellationToken ct = default)
    {
        var order = await LoadAsync(id, ct);
        await BeforeSubmitAsync(order, ct);   // <- polymorphic call
        order.Submit();
        await Uow.SaveChangesAsync(ct);
        return ToDto(order);
    }

    public async Task<TDto> CompleteAsync(int id, CancellationToken ct = default)
    {
        var order = await LoadAsync(id, ct);

        // the domain does the stock math, we just persist the movement rows it gives back
        var movements = order.Complete();
        foreach (var movement in movements)
            await Uow.StockMovements.AddAsync(movement, ct);

        // order status + product stock + movements all go in ONE SaveChanges -> one transaction.
        // If another user changed the same product in the meantime the RowVersion check fails
        // and nothing is saved (ConcurrencyException).
        await Uow.SaveChangesAsync(ct);
        return ToDto(order);
    }

    public async Task<TDto> CancelAsync(int id, CancellationToken ct = default)
    {
        var order = await LoadAsync(id, ct);
        order.Cancel();
        await Uow.SaveChangesAsync(ct);
        return ToDto(order);
    }

    public async Task DeleteDraftAsync(int id, CancellationToken ct = default)
    {
        var order = await LoadAsync(id, ct);
        if (order.Status != OrderStatus.Draft)
            throw new ConflictException("Only draft orders can be deleted. Cancel the order instead.");

        Orders.Remove(order);
        await Uow.SaveChangesAsync(ct);
    }

    // ---- helpers for the subclasses ----

    protected async Task<TOrder> LoadAsync(int id, CancellationToken ct)
        => EnsureFound(await Orders.GetWithDetailsAsync(id, ct), id);

    /// <summary>
    /// Validates every product in the request exists and adds the lines to the order.
    /// Price falls back to DefaultUnitPrice() if the user didn't type one.
    /// </summary>
    protected async Task AddItemsAsync(TOrder order, IReadOnlyCollection<OrderItemRequest> items, CancellationToken ct)
    {
        if (items.Count == 0)
            throw new DomainException("An order needs at least one item.");

        var products = (await Uow.Products.GetByIdsAsync(items.Select(i => i.ProductId), ct))
            .ToDictionary(p => p.Id);

        foreach (var item in items)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
                throw new NotFoundException(nameof(Product), item.ProductId);

            AddItem(order, product.Id, item.Quantity, item.UnitPrice ?? DefaultUnitPrice(product));
        }
    }
}
