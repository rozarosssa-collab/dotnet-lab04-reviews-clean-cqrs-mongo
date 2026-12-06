using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Dal.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).IsRequired().HasMaxLength(Category.NameMaxLength);
        builder.HasIndex(c => c.Name).IsUnique().HasDatabaseName("UQ_Categories_Name");

        // 1:N. Видалити категорію, у якій є товари, не можна (без каскаду)
        builder.HasMany(c => c.Products)
            .WithOne(p => p.Category)
            .HasForeignKey(p => p.CategoryId)
            .HasConstraintName("FK_Products_Categories")
            .OnDelete(DeleteBehavior.Restrict);

        // статичний сідінг довідника: фіксовані Id, тому міграція вставляє їх сама
        builder.HasData(
            new { Id = 1, Name = "Кавомашини" },
            new { Id = 2, Name = "Кава" });
    }
}
