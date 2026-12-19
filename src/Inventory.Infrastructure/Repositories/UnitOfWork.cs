using Inventory.Application.Common.Exceptions;
using Inventory.Application.Common.Interfaces;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

/// <summary>
/// Owns the DbContext and hands out repositories that all share it.
/// Repositories are created lazily (??=) - no point newing up 7 of them if a request only needs 1.
/// No Dispose here: the DbContext is scoped and DI already disposes it at the end of the request.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly InventoryDbContext _context;

    private IRepository<User>? _users;
    private ICategoryRepository? _categories;
    private IRepository<Supplier>? _suppliers;
    private IProductRepository? _products;
    private IStockMovementRepository? _stockMovements;
    private IOrderRepository<PurchaseOrder>? _purchaseOrders;
    private IOrderRepository<SalesOrder>? _salesOrders;

    public UnitOfWork(InventoryDbContext context)
    {
        _context = context;
    }

    public IRepository<User> Users => _users ??= new Repository<User>(_context);
    public ICategoryRepository Categories => _categories ??= new CategoryRepository(_context);
    public IRepository<Supplier> Suppliers => _suppliers ??= new Repository<Supplier>(_context);
    public IProductRepository Products => _products ??= new ProductRepository(_context);
    public IStockMovementRepository StockMovements => _stockMovements ??= new StockMovementRepository(_context);
    public IOrderRepository<PurchaseOrder> PurchaseOrders => _purchaseOrders ??= new PurchaseOrderRepository(_context);
    public IOrderRepository<SalesOrder> SalesOrders => _salesOrders ??= new SalesOrderRepository(_context);

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // translate the EF exception into our own one so the Application layer
            // doesn't need a reference to EF Core
            throw new ConcurrencyException();
        }
    }

    public async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct = default)
    {
        // if we're already inside a transaction just run it, nested transactions aren't supported
        if (_context.Database.CurrentTransaction != null)
        {
            await action();
            return;
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            await action();
            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}
