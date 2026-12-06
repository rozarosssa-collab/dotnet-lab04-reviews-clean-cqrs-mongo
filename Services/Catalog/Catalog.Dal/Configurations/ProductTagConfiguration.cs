using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Dal.Configurations;

/// <summary>M:N між товаром і міткою через явну проміжну сутність із власним полем AddedAt.</summary>
public class ProductTagConfiguration : IEntityTypeConfiguration<ProductTag>
{
    public void Configure(EntityTypeBuilder<ProductTag> builder)
    {
        builder.ToTable("ProductTags");

        builder.HasKey(pt => new { pt.ProductId, pt.TagId });            // складений ключ

        builder.Property(pt => pt.AddedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(pt => pt.Product)
            .WithMany(p => p.ProductTags)
            .HasForeignKey(pt => pt.ProductId)
            .HasConstraintName("FK_ProductTags_Products")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(pt => pt.Tag)
            .WithMany(t => t.ProductTags)
            .HasForeignKey(pt => pt.TagId)
            .HasConstraintName("FK_ProductTags_Tags")
            .OnDelete(DeleteBehavior.Cascade);

        // той самий фільтр, що й у Product: мітки видаленого товару не повертаються
        builder.HasQueryFilter(pt => !pt.Product.IsDeleted);
    }
}
