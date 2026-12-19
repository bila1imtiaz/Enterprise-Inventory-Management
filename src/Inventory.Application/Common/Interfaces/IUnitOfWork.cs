using Inventory.Domain.Entities;

namespace Inventory.Application.Common.Interfaces;

/// <summary>
/// Unit of Work - groups all repositories under one DbContext so a single
/// SaveChangesAsync commits everything together (or nothing at all).
///
/// e.g. receiving a purchase order touches the order, every product's stock and
/// adds stock movement rows. That all has to succeed as one operation.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IRepository<User> Users { get; }
    ICategoryRepository Categories { get; }
    IRepository<Supplier> Suppliers { get; }
    IProductRepository Products { get; }
    IStockMovementRepository StockMovements { get; }
    IOrderRepository<PurchaseOrder> PurchaseOrders { get; }
    IOrderRepository<SalesOrder> SalesOrders { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>Runs the action inside a db transaction, rolls back if anything throws.</summary>
    Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct = default);
}
