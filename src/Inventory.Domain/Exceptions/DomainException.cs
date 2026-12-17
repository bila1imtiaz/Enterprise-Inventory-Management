namespace Inventory.Domain.Exceptions;

/// <summary>
/// Thrown when a business rule is broken (e.g. removing more stock than we have).
/// OOP - Inheritance: extends the built-in Exception so we can catch it separately
/// in the API layer and return a 400 instead of a 500.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
