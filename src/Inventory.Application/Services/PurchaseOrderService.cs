using Inventory.Application.Common.Exceptions;
using Inventory.Application.Common.Interfaces;
using Inventory.Application.Common.Models;
using Inventory.Application.DTOs.Orders;
using Inventory.Application.Mappings;
using Inventory.Application.Services.Interfaces;
using Inventory.Domain.Entities;

namespace Inventory.Application.Services;

/// <summary>
/// Purchase orders (buying from suppliers). Workflow comes from OrderServiceBase,
/// this class only handles what's specific to POs - the supplier and using cost price.
/// </summary>
public class PurchaseOrderService
    : OrderServiceBase<PurchaseOrder, PurchaseOrderItem, PurchaseOrderDto>, IPurchaseOrderService
{
    public PurchaseOrderService(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    // OOP - Polymorphism: implementing the abstract members from the base class
    protected override IOrderRepository<PurchaseOrder> Orders => Uow.PurchaseOrders;
    protected override PurchaseOrderDto ToDto(PurchaseOrder order) => order.ToDto();
    protected override decimal DefaultUnitPrice(Product product) => product.CostPrice;   // we BUY at cost

    protected override void AddItem(PurchaseOrder order, int productId, int quantity, decimal unitPrice)
        => order.AddItem(productId, quantity, unitPrice);

    public async Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderQueryParams query, CancellationToken ct = default)
        => (await Uow.PurchaseOrders.SearchAsync(query, ct)).Map(po => po.ToSummary());

    public async Task<PurchaseOrderDto> CreateAsync(SavePurchaseOrderRequest r, CancellationToken ct = default)
    {
        await EnsureSupplierExistsAsync(r.SupplierId, ct);

        var order = new PurchaseOrder(r.SupplierId, r.ExpectedDeliveryDate, r.Notes);
        await AddItemsAsync(order, r.Items, ct);

        await Uow.PurchaseOrders.AddAsync(order, ct);
        await Uow.SaveChangesAsync(ct);

        // reload so supplier + product names are filled in for the response
        return await GetByIdAsync(order.Id, ct);
    }

    public async Task<PurchaseOrderDto> UpdateAsync(int id, SavePurchaseOrderRequest r, CancellationToken ct = default)
    {
        var order = await LoadAsync(id, ct);
        await EnsureSupplierExistsAsync(r.SupplierId, ct);

        // easiest way to edit lines: wipe them and add the new list (only allowed while Draft)
        order.UpdateHeader(r.SupplierId, r.ExpectedDeliveryDate, r.Notes);
        order.ClearLines();
        await AddItemsAsync(order, r.Items, ct);

        await Uow.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    private async Task EnsureSupplierExistsAsync(int supplierId, CancellationToken ct)
    {
        if (!await Uow.Suppliers.AnyAsync(s => s.Id == supplierId, ct))
            throw new NotFoundException(nameof(Supplier), supplierId);
    }
}
