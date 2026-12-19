# Enterprise Inventory & Order Management System

Full stack inventory and order management app for small/medium businesses.
Tracks products, suppliers, purchase orders and sales orders, with low-stock alerts
and role-based access for **Admin** and **Staff** users.

> Work in progress - building this in phases.

## Tech Stack

| Layer    | Tech                                              |
|----------|---------------------------------------------------|
| Backend  | ASP.NET Core 8 Web API, C#                        |
| Data     | Entity Framework Core 8, SQL Server               |
| Auth     | JWT (Admin / Staff roles)                         |
| Frontend | Angular, Bootstrap                                |
| Patterns | Clean Architecture, Repository + Unit of Work     |

## Project Structure

```
src/
  Inventory.Domain          -> entities, enums, business rules (no dependencies)
  Inventory.Application     -> DTOs, service interfaces, use cases
  Inventory.Infrastructure  -> EF Core DbContext, configurations, migrations, repositories
  Inventory.API             -> controllers, auth, startup
tests/
  Inventory.Tests           -> xUnit tests (domain rules + services against in-memory SQLite)
```

## OOP in the domain

- **Abstraction** - `BaseEntity`, `Order<TLine>` and `OrderLine` are abstract
- **Inheritance** - `PurchaseOrder` and `SalesOrder` both extend `Order<TLine>`
- **Polymorphism** - `Complete()` calls `ApplyStockChange()`, which adds stock for purchase orders and removes it for sales orders
- **Encapsulation** - stock can only change through `Product.IncreaseStock()` / `DecreaseStock()`
- **Interfaces** - `ISoftDeletable` is used by the DbContext to filter out deleted rows
- **Generic base classes** - `Repository<T>`, `OrderRepository<TOrder, TLine>` and `OrderServiceBase<TOrder, TLine, TDto>`
  hold the shared logic; the purchase/sales versions only override what's different
  (e.g. `SalesOrderService` overrides `BeforeSubmitAsync` to check stock)

## Data access

- **Repository pattern** - one generic `Repository<T>` + specific repositories where extra queries are needed
- **Unit of Work** - all repositories share one DbContext, `SaveChangesAsync` commits everything at once
  (receiving a PO updates the order, product stock and stock history in a single transaction)
- **Optimistic concurrency** - `RowVersion` on products, conflicts come back as a friendly 409

## Getting Started

Requirements: .NET 8 SDK, SQL Server (LocalDB works fine)

```bash
# restore the local dotnet-ef tool
dotnet tool restore

# update the connection string in src/Inventory.API/appsettings.json if you're not using LocalDB
dotnet ef database update -p src/Inventory.Infrastructure -s src/Inventory.API

dotnet run --project src/Inventory.API

# run the tests (no SQL Server needed, they use in-memory SQLite)
dotnet test
```
