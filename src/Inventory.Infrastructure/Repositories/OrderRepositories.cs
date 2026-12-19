using Inventory.Application.Common.Interfaces;
using Inventory.Application.Common.Models;
using Inventory.Application.DTOs.Orders;
using Inventory.Domain.Common;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

/// <summary>
/// Shared logic for both order repositories (filters, paging, loading lines).
/// OOP - Abstraction: abstract class, the two "holes" (how to include extra stuff and how
/// to search by supplier/customer name) are left for the subclasses to fill in.
/// </summary>
public abstract class OrderRepository<TOrder, TLine> : Repository<TOrder>, IOrderRepository<TOrder>
    where TOrder : Order<TLine>
    where TLine : OrderLine
{
    protected OrderRepository(InventoryDbContext context) : base(context) { }

    // subclass decides what to Include (POs need the supplier, SOs don't)
    protected abstract IQueryable<TOrder> IncludeParty(IQueryable<TOrder> query);

    // subclass decides which "name" the search box matches against
    protected abstract IQueryable<TOrder> FilterByParty(IQueryable<TOrder> query, string term);

    public async Task<TOrder?> GetWithDetailsAsync(int id, CancellationToken ct = default)
    {
        // IgnoreQueryFilters so lines for soft deleted products don't silently disappear from old orders
        var query = DbSet.IgnoreQueryFilters()
            .Include(o => o.Lines).ThenInclude(l => l.Product);

        return await IncludeParty(query).FirstOrDefaultAsync(o => o.Id == id, ct);
    }

    public async Task<PagedResult<TOrder>> SearchAsync(OrderQueryParams q, CancellationToken ct = default)
    {
        IQueryable<TOrder> query = IncludeParty(DbSet.IgnoreQueryFilters().Include(o => o.Lines)).AsNoTracking();

        if (q.Status.HasValue)
            query = query.Where(o => o.Status == q.Status);
        if (q.From.HasValue)
            query = query.Where(o => o.OrderDate >= q.From.Value);
        if (q.To.HasValue)
            query = query.Where(o => o.OrderDate < q.To.Value.Date.AddDays(1));   // include the whole "To" day

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            query = FilterByParty(query, term);
        }

        query = query.OrderByDescending(o => o.OrderDate);

        var (items, total) = await PageAsync(query, q.Page, q.PageSize, ct);
        return new PagedResult<TOrder>(items, total, q.Page, q.PageSize);
    }
}

public class PurchaseOrderRepository : OrderRepository<PurchaseOrder, PurchaseOrderItem>
{
    public PurchaseOrderRepository(InventoryDbContext context) : base(context) { }

    protected override IQueryable<PurchaseOrder> IncludeParty(IQueryable<PurchaseOrder> query)
        => query.Include(po => po.Supplier);

    protected override IQueryable<PurchaseOrder> FilterByParty(IQueryable<PurchaseOrder> query, string term)
        => query.Where(po => po.OrderNumber.Contains(term) || po.Supplier!.Name.Contains(term));
}

public class SalesOrderRepository : OrderRepository<SalesOrder, SalesOrderItem>
{
    public SalesOrderRepository(InventoryDbContext context) : base(context) { }

    // nothing extra to load, customer info lives on the order itself
    protected override IQueryable<SalesOrder> IncludeParty(IQueryable<SalesOrder> query) => query;

    protected override IQueryable<SalesOrder> FilterByParty(IQueryable<SalesOrder> query, string term)
        => query.Where(so => so.OrderNumber.Contains(term) || so.CustomerName.Contains(term));
}
