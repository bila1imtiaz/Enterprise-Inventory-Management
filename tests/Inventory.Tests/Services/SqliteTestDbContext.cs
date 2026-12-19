using Inventory.Domain.Entities;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Tests.Services;

/// <summary>
/// SQL Server fills rowversion columns by itself, SQLite doesn't (NOT NULL error on insert).
/// OOP - Inheritance + overriding: reuse the real context and just patch that one column for tests.
/// </summary>
public class SqliteTestDbContext : InventoryDbContext
{
    public SqliteTestDbContext(DbContextOptions<InventoryDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>()
            .Property(p => p.RowVersion)
            .HasDefaultValueSql("randomblob(8)");
    }
}
