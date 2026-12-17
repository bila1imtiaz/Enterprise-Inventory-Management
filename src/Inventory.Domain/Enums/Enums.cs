namespace Inventory.Domain.Enums;

// keeping all the small enums in one file, they're tiny and easier to find this way

public enum UserRole
{
    Admin = 1,
    Staff = 2
}

public enum OrderStatus
{
    Draft = 0,
    Submitted = 1,
    Completed = 2,   // purchase order -> received, sales order -> shipped
    Cancelled = 3
}

public enum StockMovementType
{
    PurchaseReceived = 1,
    SaleShipped = 2,
    ManualAdjustment = 3
}
