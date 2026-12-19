using Inventory.Application.DTOs.Catalog;
using Inventory.Application.DTOs.Orders;
using Inventory.Application.DTOs.Products;
using Inventory.Domain.Common;
using Inventory.Domain.Entities;

namespace Inventory.Application.Mappings;

/// <summary>
/// Entity -> DTO mapping. Doing it by hand instead of AutoMapper - it's not that many
/// classes and this way there's no magic, you can just F12 into it.
/// </summary>
public static class MappingExtensions
{
    public static CategoryDto ToDto(this Category c, int productCount = 0)
        => new(c.Id, c.Name, c.Description, productCount);

    public static SupplierDto ToDto(this Supplier s)
        => new(s.Id, s.Name, s.ContactPerson, s.Email, s.Phone, s.Address, s.CreatedAt);

    public static ProductDto ToDto(this Product p)
        => new(p.Id, p.Sku, p.Name, p.Description,
               p.UnitPrice, p.CostPrice, p.QuantityInStock, p.ReorderLevel, p.IsLowStock,
               p.CategoryId, p.Category?.Name,
               p.SupplierId, p.Supplier?.Name,
               p.CreatedAt, p.UpdatedAt);

    public static StockMovementDto ToDto(this StockMovement m)
        => new(m.Id, m.Type.ToString(), m.QuantityChange, m.QuantityAfter, m.Reference, m.Note, m.CreatedAt);

    // OOP - Polymorphism: works for any OrderLine subclass (PurchaseOrderItem or SalesOrderItem)
    public static OrderItemDto ToDto(this OrderLine line)
        => new(line.ProductId,
               line.Product?.Sku ?? string.Empty,
               line.Product?.Name ?? "(deleted product)",
               line.Quantity, line.UnitPrice, line.LineTotal);

    public static PurchaseOrderDto ToDto(this PurchaseOrder po)
        => new(po.Id, po.OrderNumber, po.SupplierId, po.Supplier?.Name ?? string.Empty,
               po.OrderDate, po.ExpectedDeliveryDate, po.Status.ToString(), po.Notes,
               po.TotalAmount, po.CompletedAt,
               po.Lines.Select(l => l.ToDto()).ToList());

    public static SalesOrderDto ToDto(this SalesOrder so)
        => new(so.Id, so.OrderNumber, so.CustomerName, so.CustomerEmail, so.ShippingAddress,
               so.OrderDate, so.Status.ToString(), so.Notes,
               so.TotalAmount, so.CompletedAt,
               so.Lines.Select(l => l.ToDto()).ToList());

    public static OrderSummaryDto ToSummary(this PurchaseOrder po)
        => new(po.Id, po.OrderNumber, po.Supplier?.Name ?? string.Empty, po.OrderDate,
               po.Status.ToString(), po.TotalAmount, po.Lines.Count);

    public static OrderSummaryDto ToSummary(this SalesOrder so)
        => new(so.Id, so.OrderNumber, so.CustomerName, so.OrderDate,
               so.Status.ToString(), so.TotalAmount, so.Lines.Count);
}
