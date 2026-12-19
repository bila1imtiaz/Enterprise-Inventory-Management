using Inventory.Application.Common.Exceptions;
using Inventory.Application.Common.Interfaces;

namespace Inventory.Application.Services;

/// <summary>
/// Every service needs the unit of work and the same "throw 404 if null" check.
/// OOP - Inheritance: all services extend this instead of repeating it.
/// OOP - Abstraction: abstract, it's not a service on its own.
/// </summary>
public abstract class BaseService
{
    protected readonly IUnitOfWork Uow;

    protected BaseService(IUnitOfWork unitOfWork)
    {
        Uow = unitOfWork;
    }

    protected static T EnsureFound<T>(T? entity, object key) where T : class
        => entity ?? throw new NotFoundException(typeof(T).Name, key);
}
