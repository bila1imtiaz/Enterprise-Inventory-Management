using System.Linq.Expressions;
using Inventory.Application.Common.Interfaces;
using Inventory.Domain.Common;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

/// <summary>
/// Generic EF Core repository.
/// OOP - Inheritance: ProductRepository, CategoryRepository etc. extend this and only add what's special.
/// OOP - Polymorphism: methods are virtual so a subclass can override e.g. GetByIdAsync
///       to Include() related data (see ProductRepository).
/// OOP - Encapsulation: the DbContext is protected - visible to subclasses, hidden from everyone else.
///
/// Note: no SaveChanges in here on purpose. Saving is the Unit of Work's job.
/// </summary>
public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly InventoryDbContext Context;
    protected readonly DbSet<T> DbSet;

    public Repository(InventoryDbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
        => await DbSet.FirstOrDefaultAsync(e => e.Id == id, ct);

    public virtual async Task<IReadOnlyList<T>> ListAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default)
    {
        IQueryable<T> query = DbSet;
        if (predicate != null)
            query = query.Where(predicate);

        return await query.ToListAsync(ct);
    }

    public virtual Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
        => DbSet.AnyAsync(predicate, ct);

    public virtual Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default)
        => predicate == null ? DbSet.CountAsync(ct) : DbSet.CountAsync(predicate, ct);

    public virtual async Task AddAsync(T entity, CancellationToken ct = default)
        => await DbSet.AddAsync(entity, ct);

    public virtual void Update(T entity) => DbSet.Update(entity);

    public virtual void Remove(T entity) => DbSet.Remove(entity);

    // little helper for the paged searches in the subclasses
    protected static async Task<(List<T> Items, int Total)> PageAsync(IQueryable<T> query, int page, int pageSize, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }
}
