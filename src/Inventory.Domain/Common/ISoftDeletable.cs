namespace Inventory.Domain.Common;

/// <summary>
/// Things like products and suppliers are referenced by old orders,
/// so we never hard delete them - we just flag them as deleted.
/// OOP - Interface: any entity that "can be soft deleted" implements this contract,
/// and the DbContext uses it to apply a global query filter.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }
    void SoftDelete();
}
