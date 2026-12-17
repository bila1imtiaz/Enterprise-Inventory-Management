using Inventory.Domain.Common;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

/// <summary>
/// Both order types share a lot of columns, so the common mapping lives in this abstract
/// generic class and the concrete configs just add their own bits.
/// OOP - Abstraction + Inheritance + Generics, same idea as Order&lt;TLine&gt; in the domain.
/// </summary>
public abstract class OrderConfigurationBase<TOrder, TLine> : IEntityTypeConfiguration<TOrder>
    where TOrder : Order<TLine>
    where TLine : OrderLine
{
    public virtual void Configure(EntityTypeBuilder<TOrder> builder)
    {
        builder.Property(o => o.OrderNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(o => o.OrderNumber).IsUnique();

        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.Notes).HasMaxLength(1000);
        builder.Property(o => o.TotalAmount).HasPrecision(18, 2);

        // EF writes straight to the private _lines list
        builder.Navigation(o => o.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    // shared line config, called from the *ItemConfiguration classes below
    internal static void ConfigureLineFor(EntityTypeBuilder<TLine> line)
    {
        line.Property(l => l.UnitPrice).HasPrecision(18, 2);
        line.Ignore(l => l.LineTotal);

        line.HasOne(l => l.Product)
            .WithMany()
            .HasForeignKey(l => l.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseOrderConfiguration : OrderConfigurationBase<PurchaseOrder, PurchaseOrderItem>
{
    // OOP - Polymorphism: overriding the base Configure and then calling base.Configure
    public override void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        base.Configure(builder);
        builder.ToTable("PurchaseOrders");

        builder.HasOne(po => po.Supplier)
               .WithMany()
               .HasForeignKey(po => po.SupplierId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(po => po.Lines)
               .WithOne()
               .HasForeignKey(i => i.PurchaseOrderId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PurchaseOrderItemConfiguration : IEntityTypeConfiguration<PurchaseOrderItem>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderItem> builder)
    {
        builder.ToTable("PurchaseOrderItems");
        OrderConfigurationBase<PurchaseOrder, PurchaseOrderItem>.ConfigureLineFor(builder);
    }
}

public class SalesOrderConfiguration : OrderConfigurationBase<SalesOrder, SalesOrderItem>
{
    public override void Configure(EntityTypeBuilder<SalesOrder> builder)
    {
        base.Configure(builder);
        builder.ToTable("SalesOrders");

        builder.Property(so => so.CustomerName).HasMaxLength(150).IsRequired();
        builder.Property(so => so.CustomerEmail).HasMaxLength(150);
        builder.Property(so => so.ShippingAddress).HasMaxLength(300);

        builder.HasMany(so => so.Lines)
               .WithOne()
               .HasForeignKey(i => i.SalesOrderId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

public class SalesOrderItemConfiguration : IEntityTypeConfiguration<SalesOrderItem>
{
    public void Configure(EntityTypeBuilder<SalesOrderItem> builder)
    {
        builder.ToTable("SalesOrderItems");
        OrderConfigurationBase<SalesOrder, SalesOrderItem>.ConfigureLineFor(builder);
    }
}
