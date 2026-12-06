using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Dal.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products", t =>
        {
            t.HasCheckConstraint("CK_Products_Price", "[Price] > 0");
            t.HasCheckConstraint("CK_Products_Stock", "[StockQuantity] >= 0");
            t.HasCheckConstraint("CK_Products_Roast", "[RoastLevel] IN ('', 'light', 'medium', 'dark')");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Sku).IsRequired().HasMaxLength(Product.SkuMaxLength);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(Product.NameMaxLength);
        builder.Property(p => p.Price).HasColumnType("decimal(18,2)");

        // у БД ступінь обсмаження — короткий рядок, у коді — enum
        builder.Property(p => p.RoastLevel)
            .HasMaxLength(20)
            .HasConversion(
                level => level == RoastLevel.None ? "" : level.ToString().ToLowerInvariant(),
                text => text == "" ? RoastLevel.None : Enum.Parse<RoastLevel>(text, true));

        builder.Property(p => p.CreatedAt).HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(p => p.UpdatedAt).HasColumnType("datetime2(3)");

        builder.HasIndex(p => p.Sku).IsUnique().HasDatabaseName("UQ_Products_Sku");
        builder.HasIndex(p => p.Name);
        // найчастіший запит: список товарів категорії
        builder.HasIndex(p => new { p.CategoryId, p.IsDeleted })
            .IncludeProperties(p => new { p.Name, p.Price })
            .HasDatabaseName("IX_Products_Category");

        // м'яке видалення: видалені товари не потрапляють у жодну вибірку
        builder.HasQueryFilter(p => !p.IsDeleted);

        // 1:1 — ProductDetail.ProductId є і первинним, і зовнішнім ключем
        builder.HasOne(p => p.Detail)
            .WithOne(d => d.Product)
            .HasForeignKey<ProductDetail>(d => d.ProductId)
            .HasConstraintName("FK_ProductDetails_Products")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
