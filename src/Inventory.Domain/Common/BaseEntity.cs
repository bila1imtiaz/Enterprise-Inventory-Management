namespace Inventory.Domain.Common;

/// <summary>
/// Root class for every table in the system.
/// OOP - Abstraction: nobody should ever create a plain "BaseEntity",
/// so it's marked abstract and only concrete entities (Product, Supplier...) can be instantiated.
/// OOP - Inheritance: all entities get Id + audit timestamps for free from here.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; protected set; }

    // set once when the row is first inserted (DbContext handles this, see InventoryDbContext.SaveChangesAsync)
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // OOP - Encapsulation: timestamps have private setters, only these methods can touch them
    public void MarkCreated() => CreatedAt = DateTime.UtcNow;
    public void MarkUpdated() => UpdatedAt = DateTime.UtcNow;
}
