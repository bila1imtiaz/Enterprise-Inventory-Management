using System.ComponentModel.DataAnnotations;

namespace Inventory.Application.DTOs.Catalog;

// ---- Categories ----

public record CategoryDto(int Id, string Name, string? Description, int ProductCount);

public class SaveCategoryRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}

// ---- Suppliers ----

public record SupplierDto(
    int Id,
    string Name,
    string? ContactPerson,
    string? Email,
    string? Phone,
    string? Address,
    DateTime CreatedAt);

public class SaveSupplierRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    public string? ContactPerson { get; set; }

    [EmailAddress, StringLength(150)]
    public string? Email { get; set; }

    [Phone, StringLength(30)]
    public string? Phone { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }
}
