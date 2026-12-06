using AutoMapper;
using Reviews.Application.Commands.CreateReview;
using Reviews.Application.Queries.GetReviewsList;
using Reviews.WebApi.Models;

namespace Reviews.WebApi.Mapping;

/// <summary>Моделі запитів API → команди й запити MediatR. Сутності → DTO мапить профіль в Application.</summary>
public sealed class ReviewProfile : Profile
{
    public ReviewProfile()
    {
        CreateMap<CreateReviewRequest, CreateReviewCommand>();
        CreateMap<ReviewsListRequest, GetReviewsListQuery>();
    }
}
