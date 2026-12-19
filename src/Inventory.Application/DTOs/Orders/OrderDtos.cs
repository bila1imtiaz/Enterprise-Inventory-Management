using System.ComponentModel.DataAnnotations;
using Inventory.Application.Common.Models;
using Inventory.Domain.Enums;

namespace Inventory.Application.DTOs.Orders;

public record OrderItemDto(
    int ProductId,
    string Sku,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

/// <summary>
/// One row in the orders list. Same shape for POs and SOs -
/// PartyName is the supplier for a PO and the customer for an SO.
/// </summary>
public record OrderSummaryDto(
    int Id,
    string OrderNumber,
    string PartyName,
    DateTime OrderDate,
    string Status,
    decimal TotalAmount,
    int ItemCount);

public record PurchaseOrderDto(
    int Id,
    string OrderNumber,
    int SupplierId,
    string SupplierName,
    DateTime OrderDate,
    DateTime? ExpectedDeliveryDate,
    string Status,
    string? Notes,
    decimal TotalAmount,
    DateTime? CompletedAt,
    IReadOnlyList<OrderItemDto> Items);

public record SalesOrderDto(
    int Id,
    string OrderNumber,
    string CustomerName,
    string? CustomerEmail,
    string? ShippingAddress,
    DateTime OrderDate,
    string Status,
    string? Notes,
    decimal TotalAmount,
    DateTime? CompletedAt,
    IReadOnlyList<OrderItemDto> Items);

// ---- requests ----

public class OrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, 1_000_000)]
    public int Quantity { get; set; }

    // optional - if left empty we use the product's cost price (PO) or selling price (SO)
    [Range(0, 10_000_000)]
    public decimal? UnitPrice { get; set; }
}

/// <summary>
/// OOP - Abstraction/Inheritance: both order requests share Notes + Items,
/// so the services can validate the items in one place.
/// </summary>
public abstract class SaveOrderRequest
{
    [StringLength(1000)]
    public string? Notes { get; set; }

    [Required, MinLength(1, ErrorMessage = "Add at least one item.")]
    public List<OrderItemRequest> Items { get; set; } = new();
}

public class SavePurchaseOrderRequest : SaveOrderRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Please select a supplier.")]
    public int SupplierId { get; set; }

    public DateTime? ExpectedDeliveryDate { get; set; }
}

public class SaveSalesOrderRequest : SaveOrderRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string CustomerName { get; set; } = string.Empty;

    [EmailAddress, StringLength(150)]
    public string? CustomerEmail { get; set; }

    [StringLength(300)]
    public string? ShippingAddress { get; set; }
}

public class OrderQueryParams : PagingParams
{
    public OrderStatus? Status { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}
