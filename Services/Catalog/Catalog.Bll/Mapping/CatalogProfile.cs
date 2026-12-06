using AutoMapper;
using Catalog.Bll.Dto;
using Catalog.Domain.Entities;

namespace Catalog.Bll.Mapping;

public class CatalogProfile : Profile
{
    public CatalogProfile()
    {
        CreateMap<Product, ProductDto>()
            .ForCtorParam(nameof(ProductDto.RoastLevel), o => o.MapFrom(p => RoastLevelText.ToText(p.RoastLevel)));

        CreateMap<Product, ProductDetailsDto>()
            .ForCtorParam(nameof(ProductDetailsDto.RoastLevel), o => o.MapFrom(p => RoastLevelText.ToText(p.RoastLevel)))
            .ForCtorParam(nameof(ProductDetailsDto.Description), o => o.MapFrom(p => p.Detail != null ? p.Detail.Description : null))
            .ForCtorParam(nameof(ProductDetailsDto.Manufacturer), o => o.MapFrom(p => p.Detail != null ? p.Detail.Manufacturer : null))
            .ForCtorParam(nameof(ProductDetailsDto.Tags), o => o.MapFrom(p => p.ProductTags));

        CreateMap<ProductTag, ProductTagDto>()
            .ForCtorParam(nameof(ProductTagDto.Name), o => o.MapFrom(pt => pt.Tag.Name));

        CreateMap<Category, CategoryDto>();
        CreateMap<Product, CategoryProductDto>();
        CreateMap<Category, CategoryWithProductsDto>();

        CreateMap<Tag, TagDto>();
    }
}
