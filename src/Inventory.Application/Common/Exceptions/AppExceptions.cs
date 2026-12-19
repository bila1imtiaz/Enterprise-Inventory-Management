namespace Inventory.Application.Common.Exceptions;

// Custom exceptions the API layer will turn into proper HTTP status codes.
// OOP - Inheritance: all of them extend AppException, so the error middleware can
// catch the base type and read the StatusCode instead of having a giant if/else.

public abstract class AppException : Exception
{
    public abstract int StatusCode { get; }

    protected AppException(string message) : base(message) { }
}

public class NotFoundException : AppException
{
    public override int StatusCode => 404;

    public NotFoundException(string entityName, object key)
        : base($"{entityName} with id '{key}' was not found.") { }
}

public class ConflictException : AppException
{
    public override int StatusCode => 409;

    public ConflictException(string message) : base(message) { }
}

/// <summary>Someone else saved the same record first (row version mismatch).</summary>
public class ConcurrencyException : AppException
{
    public override int StatusCode => 409;

    public ConcurrencyException()
        : base("This record was changed by another user. Please reload and try again.") { }
}

public class UnauthorizedAppException : AppException
{
    public override int StatusCode => 401;

    public UnauthorizedAppException(string message) : base(message) { }
}
