using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using MediatR;
using MongoDB.Bson;
using NSubstitute;
using Reviews.Application;
using Reviews.Application.Commands.CreateReview;
using Reviews.Application.Commands.DeleteReview;
using Reviews.Application.Commands.PublishReview;
using Reviews.Application.Commands.UpdateReview;
using Reviews.Application.Common.Interfaces;
using Reviews.Application.Common.Services;
using Reviews.Application.Dto;
using Reviews.Application.Mapping;
using Reviews.Application.Queries.GetReviewById;
using Reviews.Domain.Entities;
using Reviews.Domain.Exceptions;
using Reviews.Domain.Interfaces;
using Reviews.Domain.ValueObjects;

namespace Reviews.Tests;

public class HandlerTests
{
    private readonly IReviewRepository _reviews = Substitute.For<IReviewRepository>();
    private readonly IReviewQueries _queries = Substitute.For<IReviewQueries>();
    private readonly IProductStatsRepository _statsRepo = Substitute.For<IProductStatsRepository>();
    private readonly ProductStatsUpdater _stats;
    private readonly IMapper _mapper =
        new MapperConfiguration(c => c.AddProfile<ReviewMappingProfile>(), NullLoggerFactory.Instance).CreateMapper();

    public HandlerTests()
    {
        _stats = new ProductStatsUpdater(_queries, _statsRepo);
        _queries.GetRatingSummaryAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new RatingSummary(2, 4.5));
    }

    private static Review NewReview() =>
        new(1, "Еспресо-машина", new Author(Guid.NewGuid(), "Влад"), new Rating(5), "Гарна машина");

    [Fact]
    public async Task Create_saves_the_review_and_returns_its_object_id_as_string()
    {
        Review? saved = null;
        await _reviews.AddAsync(Arg.Do<Review>(r => saved = r), Arg.Any<CancellationToken>());
        var handler = new CreateReviewCommandHandler(_reviews);

        var id = await handler.Handle(
            new CreateReviewCommand(1, "Еспресо-машина", Guid.NewGuid(), "Влад", 5, "Гарна"), default);

        Assert.NotNull(saved);
        Assert.Equal(saved!.Id.ToString(), id);
        Assert.True(ObjectId.TryParse(id, out _));
    }

    [Fact]
    public async Task Update_with_stale_expected_version_is_a_conflict_and_does_not_write()
    {
        var review = NewReview();
        _reviews.GetByIdAsync(review.Id, Arg.Any<CancellationToken>()).Returns(review);
        var handler = new UpdateReviewCommandHandler(_reviews, _stats, _mapper);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new UpdateReviewCommand(review.Id.ToString(), 7, 4, "новий текст"), default));

        await _reviews.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task Update_with_current_version_changes_the_review_and_returns_dto()
    {
        var review = NewReview();
        _reviews.GetByIdAsync(review.Id, Arg.Any<CancellationToken>()).Returns(review);
        // репозиторій піднімає версію сам, тому імітуємо це
        _reviews.UpdateAsync(review, Arg.Any<CancellationToken>()).Returns(_ => { review.BumpVersion(); return Task.CompletedTask; });
        var handler = new UpdateReviewCommandHandler(_reviews, _stats, _mapper);

        var dto = await handler.Handle(new UpdateReviewCommand(review.Id.ToString(), 1, 3, "інший текст"), default);

        Assert.Equal(3, dto.Rating);
        Assert.Equal("інший текст", dto.Text);
        Assert.Equal(2, dto.Version);
        Assert.Equal(review.Id.ToString(), dto.Id);
    }

    [Fact]
    public async Task Update_of_unknown_review_is_not_found()
    {
        var handler = new UpdateReviewCommandHandler(_reviews, _stats, _mapper);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateReviewCommand(ObjectId.GenerateNewId().ToString(), null, 4, "текст"), default));
    }

    [Fact]
    public async Task Publish_marks_review_published_and_refreshes_product_stats()
    {
        var review = NewReview();
        _reviews.GetByIdAsync(review.Id, Arg.Any<CancellationToken>()).Returns(review);
        var handler = new PublishReviewCommandHandler(_reviews, _stats);

        await handler.Handle(new PublishReviewCommand(review.Id.ToString()), default);

        Assert.True(review.IsPublished);
        await _reviews.Received(1).UpdateAsync(review, Arg.Any<CancellationToken>());
        await _statsRepo.Received(1).SaveAsync(
            Arg.Is<ProductStats>(s => s.ProductId == 1 && s.ReviewCount == 2 && s.AverageRating == 4.5),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_of_unpublished_review_does_not_touch_stats()
    {
        var review = NewReview();
        _reviews.GetByIdAsync(review.Id, Arg.Any<CancellationToken>()).Returns(review);
        _reviews.DeleteAsync(review.Id, Arg.Any<CancellationToken>()).Returns(true);
        var handler = new DeleteReviewCommandHandler(_reviews, _stats);

        await handler.Handle(new DeleteReviewCommand(review.Id.ToString()), default);

        await _statsRepo.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
    }

    [Fact]
    public async Task Delete_of_unknown_review_is_not_found()
    {
        var handler = new DeleteReviewCommandHandler(_reviews, _stats);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteReviewCommand(ObjectId.GenerateNewId().ToString()), default));
    }

    [Fact]
    public async Task GetById_of_missing_review_is_not_found()
    {
        var handler = new GetReviewByIdQueryHandler(_queries);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetReviewByIdQuery(ObjectId.GenerateNewId().ToString()), default));
    }

    [Fact]
    public async Task Full_pipeline_rejects_rating_ten_before_the_handler_runs()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication(new ConfigurationBuilder().Build());
        services.AddSingleton(_reviews);
        services.AddSingleton(_queries);
        services.AddSingleton(_statsRepo);
        services.AddSingleton(_mapper);
        await using var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        await Assert.ThrowsAsync<FluentValidation.ValidationException>(() => sender.Send(
            new CreateReviewCommand(1, "Еспресо-машина", Guid.NewGuid(), "Влад", 10, "Гарна")));

        await _reviews.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Full_pipeline_runs_the_handler_for_a_valid_command()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication(new ConfigurationBuilder().Build());
        services.AddSingleton(_reviews);
        services.AddSingleton(_queries);
        services.AddSingleton(_statsRepo);
        services.AddSingleton(_mapper);
        await using var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        var id = await sender.Send(
            new CreateReviewCommand(1, "Еспресо-машина", Guid.NewGuid(), "Влад", 5, "Гарна"));

        Assert.True(ObjectId.TryParse(id, out _));
        await _reviews.Received(1).AddAsync(Arg.Any<Review>(), Arg.Any<CancellationToken>());
    }
}
