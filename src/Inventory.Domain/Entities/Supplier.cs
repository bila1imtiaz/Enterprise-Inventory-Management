using Inventory.Domain.Common;
using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Entities;

/// <summary>
/// A vendor we buy stock from. Inherits BaseEntity (Inheritance) and
/// implements ISoftDeletable (Interface / Polymorphism) because old purchase orders still point to it.
/// </summary>
public class Supplier : BaseEntity, ISoftDeletable
{
    public string Name { get; private set; } = string.Empty;
    public string? ContactPerson { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? Address { get; private set; }
    public bool IsDeleted { get; private set; }

    private readonly List<Product> _products = new();
    public IReadOnlyCollection<Product> Products => _products;

    private Supplier() { }

    public Supplier(string name, string? contactPerson, string? email, string? phone, string? address)
    {
        UpdateDetails(name, contactPerson, email, phone, address);
    }

    // one method to update everything - keeps the validation in a single place
    public void UpdateDetails(string name, string? contactPerson, string? email, string? phone, string? address)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Supplier name is required.");

        Name = name.Trim();
        ContactPerson = contactPerson?.Trim();
        Email = email?.Trim().ToLowerInvariant();
        Phone = phone?.Trim();
        Address = address?.Trim();
    }

    public void SoftDelete() => IsDeleted = true;
}
