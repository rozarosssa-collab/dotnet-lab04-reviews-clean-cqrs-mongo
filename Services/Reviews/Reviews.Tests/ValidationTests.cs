using FluentValidation;
using MediatR;
using NSubstitute;
using Reviews.Application.Behaviors;
using Reviews.Application.Commands.CreateReview;
using Reviews.Application.Commands.DeleteReview;
using Reviews.Application.Commands.UpdateReview;
using Reviews.Application.Queries.GetReviewsList;
using Reviews.Domain.Interfaces;

namespace Reviews.Tests;

public class ValidationTests
{
    private static CreateReviewCommand ValidCreate() =>
        new(1, "Еспресо-машина", Guid.NewGuid(), "Влад", 5, "Гарна машина");

    private static CreateReviewCommandValidator CreateValidator(bool alreadyReviewed = false)
    {
        var repo = Substitute.For<IReviewRepository>();
        repo.ExistsAsync(Arg.Any<int>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(alreadyReviewed);
        return new CreateReviewCommandValidator(repo);
    }

    [Fact]
    public async Task Valid_create_command_passes()
    {
        var result = await CreateValidator().ValidateAsync(ValidCreate());
        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Rating_ten_and_empty_text_are_reported_together()
    {
        var result = await CreateValidator().ValidateAsync(ValidCreate() with { Rating = 10, Text = "" });

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateReviewCommand.Rating));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateReviewCommand.Text));
    }

    [Fact]
    public async Task Second_review_of_the_same_product_by_the_same_customer_is_rejected_by_the_async_rule()
    {
        var result = await CreateValidator(alreadyReviewed: true).ValidateAsync(ValidCreate());

        var error = Assert.Single(result.Errors);
        Assert.Equal("You have already reviewed this product", error.ErrorMessage);
    }

    [Fact]
    public async Task Async_rule_does_not_hit_the_database_when_cheap_rules_already_failed()
    {
        var repo = Substitute.For<IReviewRepository>();
        var validator = new CreateReviewCommandValidator(repo);

        await validator.ValidateAsync(ValidCreate() with { ProductId = 0 });

        await repo.DidNotReceiveWithAnyArgs().ExistsAsync(default, default);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("zzzzzzzzzzzzzzzzzzzzzzzz")]
    public async Task Malformed_object_id_is_rejected(string id)
    {
        Assert.False((await new DeleteReviewCommandValidator().ValidateAsync(new DeleteReviewCommand(id))).IsValid);
        Assert.False((await new UpdateReviewCommandValidator()
            .ValidateAsync(new UpdateReviewCommand(id, null, 5, "текст"))).IsValid);
    }

    [Fact]
    public async Task Well_formed_object_id_is_accepted()
    {
        var result = await new DeleteReviewCommandValidator()
            .ValidateAsync(new DeleteReviewCommand("6b154aa7f13d695aede98301"));
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0, 20, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 101, false)]
    [InlineData(1, 100, true)]
    [InlineData(3, 10, true)]
    public async Task List_query_checks_paging_bounds(int page, int pageSize, bool valid)
    {
        var result = await new GetReviewsListQueryValidator()
            .ValidateAsync(new GetReviewsListQuery(Page: page, PageSize: pageSize));
        Assert.Equal(valid, result.IsValid);
    }

    [Fact]
    public async Task ValidationBehavior_collects_all_failures_and_never_calls_the_handler()
    {
        var behavior = new ValidationBehavior<CreateReviewCommand, string>([CreateValidator()]);
        var handlerCalled = false;

        var ex = await Assert.ThrowsAsync<ValidationException>(() => behavior.Handle(
            ValidCreate() with { Rating = 10, Text = "", AuthorName = "" },
            _ => { handlerCalled = true; return Task.FromResult("id"); },
            CancellationToken.None));

        Assert.False(handlerCalled);
        Assert.True(ex.Errors.Count() >= 3);
    }

    [Fact]
    public async Task ValidationBehavior_without_validators_calls_the_handler()
    {
        var behavior = new ValidationBehavior<CreateReviewCommand, string>([]);

        var result = await behavior.Handle(ValidCreate(), _ => Task.FromResult("id"), CancellationToken.None);

        Assert.Equal("id", result);
    }
}
