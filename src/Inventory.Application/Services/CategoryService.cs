using Inventory.Application.Common.Exceptions;
using Inventory.Application.Common.Interfaces;
using Inventory.Application.DTOs.Catalog;
using Inventory.Application.Mappings;
using Inventory.Application.Services.Interfaces;
using Inventory.Domain.Entities;

namespace Inventory.Application.Services;

public class CategoryService : BaseService, ICategoryService
{
    public CategoryService(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default)
    {
        var rows = await Uow.Categories.GetAllWithProductCountAsync(ct);
        return rows.Select(r => r.Category.ToDto(r.ProductCount)).ToList();
    }

    public async Task<CategoryDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var category = EnsureFound(await Uow.Categories.GetByIdAsync(id, ct), id);
        var count = await Uow.Products.CountAsync(p => p.CategoryId == id, ct);
        return category.ToDto(count);
    }

    public async Task<CategoryDto> CreateAsync(SaveCategoryRequest request, CancellationToken ct = default)
    {
        await EnsureNameIsFreeAsync(request.Name, excludeId: null, ct);

        var category = new Category(request.Name, request.Description);
        await Uow.Categories.AddAsync(category, ct);
        await Uow.SaveChangesAsync(ct);

        return category.ToDto();
    }

    public async Task<CategoryDto> UpdateAsync(int id, SaveCategoryRequest request, CancellationToken ct = default)
    {
        var category = EnsureFound(await Uow.Categories.GetByIdAsync(id, ct), id);
        await EnsureNameIsFreeAsync(request.Name, excludeId: id, ct);

        category.Rename(request.Name);
        category.UpdateDescription(request.Description);
        await Uow.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var category = EnsureFound(await Uow.Categories.GetByIdAsync(id, ct), id);

        // FK is Restrict, so check first and give a friendly message instead of a SQL error
        if (await Uow.Products.IsCategoryInUseAsync(id, ct))
            throw new ConflictException("This category still has products (or archived products) linked to it.");

        Uow.Categories.Remove(category);
        await Uow.SaveChangesAsync(ct);
    }

    private async Task EnsureNameIsFreeAsync(string name, int? excludeId, CancellationToken ct)
    {
        var trimmed = name.Trim();
        var taken = await Uow.Categories.AnyAsync(c => c.Name == trimmed && c.Id != (excludeId ?? 0), ct);
        if (taken)
            throw new ConflictException($"A category named '{trimmed}' already exists.");
    }
}
