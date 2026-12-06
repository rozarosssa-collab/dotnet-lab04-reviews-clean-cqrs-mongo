using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using Reviews.Application.Commands.CreateReview;
using Reviews.Application.Dto;
using Reviews.Application.Mapping;
using Reviews.Application.Queries.GetReviewsList;
using Reviews.Domain.Entities;
using Reviews.Domain.ValueObjects;
using Reviews.WebApi.Mapping;
using Reviews.WebApi.Models;

namespace Reviews.Tests;

public class MappingTests
{
    private static readonly IMapper Mapper = Configuration().CreateMapper();

    private static MapperConfiguration Configuration() => new(cfg =>
    {
        cfg.AddProfile<ReviewMappingProfile>();
        cfg.AddProfile<ReviewProfile>();
    }, NullLoggerFactory.Instance);

    [Fact]
    public void Configuration_is_valid() => Configuration().AssertConfigurationIsValid();

    [Fact]
    public void Entity_maps_to_dto_with_string_id_flattened_value_objects_and_nested_comments()
    {
        var customer = Guid.NewGuid();
        var review = new Review(1, "Еспресо-машина", new Author(customer, "Влад"), new Rating(4), "Гарна");
        var commenter = Guid.NewGuid();
        review.AddComment(commenter, "Дякую");

        var details = Mapper.Map<ReviewDetailsDto>(review);
        var row = Mapper.Map<ReviewDto>(review);

        Assert.Equal(review.Id.ToString(), details.Id);
        Assert.Equal(customer, details.CustomerId);
        Assert.Equal("Влад", details.AuthorName);
        Assert.Equal(4, details.Rating);
        var comment = Assert.Single(details.Comments);
        Assert.Equal(commenter, comment.CustomerId);
        Assert.Equal(1, row.CommentsCount);
    }

    [Fact]
    public void Request_models_map_to_commands_and_queries()
    {
        var customer = Guid.NewGuid();

        var command = Mapper.Map<CreateReviewCommand>(
            new CreateReviewRequest(3, "Кавомолка", customer, "Іра", 5, "Чудова"));
        var query = Mapper.Map<GetReviewsListQuery>(new ReviewsListRequest(ProductId: 3, Page: 2, PageSize: 5));

        Assert.Equal(new CreateReviewCommand(3, "Кавомолка", customer, "Іра", 5, "Чудова"), command);
        Assert.Equal(3, query.ProductId);
        Assert.Equal(2, query.Page);
        Assert.Equal(5, query.PageSize);
    }
}
