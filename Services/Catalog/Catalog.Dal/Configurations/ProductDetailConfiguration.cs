using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Dal.Configurations;

public class ProductDetailConfiguration : IEntityTypeConfiguration<ProductDetail>
{
    public void Configure(EntityTypeBuilder<ProductDetail> builder)
    {
        builder.ToTable("ProductDetails");
        builder.HasKey(d => d.ProductId);

        builder.Property(d => d.ProductId).ValueGeneratedNever();
        builder.Property(d => d.Description);                                   // nvarchar(max), nullable
        builder.Property(d => d.Manufacturer).HasMaxLength(ProductDetail.ManufacturerMaxLength);

        // зв'язок з товаром налаштовано на боці Product; фільтр повторюємо, щоб деталі
        // видаленого товару теж не потрапляли у вибірки
        builder.HasQueryFilter(d => !d.Product.IsDeleted);
    }
}
