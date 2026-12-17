using Inventory.Domain.Common;
using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Entities;

public class Category : BaseEntity
{
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    private readonly List<Product> _products = new();
    public IReadOnlyCollection<Product> Products => _products;

    // EF Core needs an empty ctor, private so app code is forced to use the real one below
    private Category() { }

    public Category(string name, string? description = null)
    {
        Rename(name);
        Description = description;
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Category name is required.");

        Name = name.Trim();
    }

    public void UpdateDescription(string? description) => Description = description?.Trim();
}
