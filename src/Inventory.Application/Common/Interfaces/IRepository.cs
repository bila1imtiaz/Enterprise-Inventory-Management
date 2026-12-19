using System.Linq.Expressions;
using Inventory.Domain.Common;

namespace Inventory.Application.Common.Interfaces;

/// <summary>
/// Generic repository contract.
/// OOP - Abstraction: services only talk to this interface, they have no idea EF Core
/// or SQL Server even exist. Makes the services easy to unit test with a fake repo too.
/// OOP - Generics: one interface works for every entity type that extends BaseEntity.
/// </summary>
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<T>> ListAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default);

    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);

    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default);

    Task AddAsync(T entity, CancellationToken ct = default);

    void Update(T entity);

    void Remove(T entity);
}
