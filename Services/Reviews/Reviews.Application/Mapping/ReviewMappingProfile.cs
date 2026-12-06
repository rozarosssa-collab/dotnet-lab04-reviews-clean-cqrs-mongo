using AutoMapper;
using Reviews.Application.Dto;
using Reviews.Domain.Entities;

namespace Reviews.Application.Mapping;

/// <summary>
/// Сутність → DTO: ObjectId стає рядком, об'єкти-значення розгортаються в плоскі поля,
/// вкладений масив коментарів мапиться елемент за елементом.
/// DTO — позиційні record-и, тому значення, яких немає у сутності під такою назвою, задаються
/// через ForCtorParam (ForMember діє лише на члени, що не передаються через конструктор).
/// </summary>
public sealed class ReviewMappingProfile : Profile
{
    public ReviewMappingProfile()
    {
        CreateMap<Comment, CommentDto>();

        CreateMap<Review, ReviewDto>()
            .ForCtorParam("Id", o => o.MapFrom(s => s.Id.ToString()))
            .ForCtorParam("CustomerId", o => o.MapFrom(s => s.Author.CustomerId))
            .ForCtorParam("AuthorName", o => o.MapFrom(s => s.Author.DisplayName))
            .ForCtorParam("Rating", o => o.MapFrom(s => s.Rating.Value))
            .ForCtorParam("CommentsCount", o => o.MapFrom(s => s.Comments.Count));

        CreateMap<Review, ReviewDetailsDto>()
            .ForCtorParam("Id", o => o.MapFrom(s => s.Id.ToString()))
            .ForCtorParam("CustomerId", o => o.MapFrom(s => s.Author.CustomerId))
            .ForCtorParam("AuthorName", o => o.MapFrom(s => s.Author.DisplayName))
            .ForCtorParam("Rating", o => o.MapFrom(s => s.Rating.Value))
            .ForCtorParam("Comments", o => o.MapFrom(s => s.Comments));

        CreateMap<ProductStats, ProductStatsDto>();
    }
}
