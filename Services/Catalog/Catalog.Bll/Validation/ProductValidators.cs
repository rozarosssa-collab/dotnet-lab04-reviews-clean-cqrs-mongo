using Catalog.Bll.Dto;
using Catalog.Bll.Mapping;
using Catalog.Bll.Specifications;
using FluentValidation;

namespace Catalog.Bll.Validation;

public class CreateProductDtoValidator : AbstractValidator<CreateProductDto>
{
    public CreateProductDtoValidator()
    {
        // обов'язковість і довжина вже перевірені атрибутами на DTO; тут — формат і діапазони
        RuleFor(x => x.Sku)
            .Matches("^[A-Z0-9-]+$")
            .WithMessage("SKU may contain only uppercase letters, digits and hyphens")
            .When(x => !string.IsNullOrEmpty(x.Sku));
        RuleFor(x => x.Price).GreaterThan(0).LessThanOrEqualTo(1_000_000m);
        RuleFor(x => x.CategoryId).GreaterThan(0);
        RuleFor(x => x.RoastLevel)
            .Must(RoastLevelText.IsValid)
            .WithMessage($"Roast level must be one of: {string.Join(", ", RoastLevelText.Allowed)}");
    }
}

public class UpdateProductDtoValidator : AbstractValidator<UpdateProductDto>
{
    public UpdateProductDtoValidator()
    {
        RuleFor(x => x.CategoryId).GreaterThan(0);
        RuleFor(x => x.RoastLevel)
            .Must(RoastLevelText.IsValid)
            .WithMessage($"Roast level must be one of: {string.Join(", ", RoastLevelText.Allowed)}");
    }
}

public class ChangePriceDtoValidator : AbstractValidator<ChangePriceDto>
{
    public ChangePriceDtoValidator()
    {
        RuleFor(x => x.Price).GreaterThan(0).LessThanOrEqualTo(1_000_000m);
    }
}

public class StockChangeDtoValidator : AbstractValidator<StockChangeDto>
{
    public StockChangeDtoValidator()
    {
        RuleFor(x => x.Quantity).InclusiveBetween(1, 100_000);
    }
}

public class ProductQueryValidator : AbstractValidator<ProductQuery>
{
    public ProductQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).GreaterThanOrEqualTo(1);       // верхню межу застосовує сервіс (clamp)
        RuleFor(x => x.MinPrice).GreaterThanOrEqualTo(0).When(x => x.MinPrice is not null);
        RuleFor(x => x.MaxPrice)
            .GreaterThanOrEqualTo(x => x.MinPrice!.Value)
            .WithMessage("MaxPrice must not be less than MinPrice")
            .When(x => x.MinPrice is not null && x.MaxPrice is not null);
        RuleFor(x => x.SortBy)
            .Must(s => ProductsPageSpec.SortFields.Contains(s, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"SortBy must be one of: {string.Join(", ", ProductsPageSpec.SortFields)}");
        RuleFor(x => x.SortDir)
            .Must(s => s.Equals("asc", StringComparison.OrdinalIgnoreCase) ||
                       s.Equals("desc", StringComparison.OrdinalIgnoreCase))
            .WithMessage("SortDir must be 'asc' or 'desc'");
    }
}
