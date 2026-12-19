using Inventory.Application.Common.Exceptions;
using Inventory.Application.Common.Interfaces;
using Inventory.Application.DTOs.Catalog;
using Inventory.Application.Mappings;
using Inventory.Application.Services.Interfaces;
using Inventory.Domain.Entities;

namespace Inventory.Application.Services;

public class SupplierService : BaseService, ISupplierService
{
    public SupplierService(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    public async Task<IReadOnlyList<SupplierDto>> GetAllAsync(string? search, CancellationToken ct = default)
    {
        // supplier list is small, no need for paging here
        var term = search?.Trim();
        var suppliers = string.IsNullOrEmpty(term)
            ? await Uow.Suppliers.ListAsync(ct: ct)
            : await Uow.Suppliers.ListAsync(s => s.Name.Contains(term)
                                              || (s.ContactPerson != null && s.ContactPerson.Contains(term))
                                              || (s.Email != null && s.Email.Contains(term)), ct);

        return suppliers.OrderBy(s => s.Name).Select(s => s.ToDto()).ToList();
    }

    public async Task<SupplierDto> GetByIdAsync(int id, CancellationToken ct = default)
        => EnsureFound(await Uow.Suppliers.GetByIdAsync(id, ct), id).ToDto();

    public async Task<SupplierDto> CreateAsync(SaveSupplierRequest r, CancellationToken ct = default)
    {
        await EnsureNameIsFreeAsync(r.Name, null, ct);

        var supplier = new Supplier(r.Name, r.ContactPerson, r.Email, r.Phone, r.Address);
        await Uow.Suppliers.AddAsync(supplier, ct);
        await Uow.SaveChangesAsync(ct);

        return supplier.ToDto();
    }

    public async Task<SupplierDto> UpdateAsync(int id, SaveSupplierRequest r, CancellationToken ct = default)
    {
        var supplier = EnsureFound(await Uow.Suppliers.GetByIdAsync(id, ct), id);
        await EnsureNameIsFreeAsync(r.Name, id, ct);

        supplier.UpdateDetails(r.Name, r.ContactPerson, r.Email, r.Phone, r.Address);
        await Uow.SaveChangesAsync(ct);

        return supplier.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var supplier = EnsureFound(await Uow.Suppliers.GetByIdAsync(id, ct), id);

        // soft delete - purchase orders still reference this supplier
        supplier.SoftDelete();
        await Uow.SaveChangesAsync(ct);
    }

    private async Task EnsureNameIsFreeAsync(string name, int? excludeId, CancellationToken ct)
    {
        var trimmed = name.Trim();
        if (await Uow.Suppliers.AnyAsync(s => s.Name == trimmed && s.Id != (excludeId ?? 0), ct))
            throw new ConflictException($"Supplier '{trimmed}' already exists.");
    }
}
