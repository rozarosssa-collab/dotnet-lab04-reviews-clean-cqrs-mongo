using MongoDB.Bson;
using Reviews.Domain.Entities;
using Reviews.Domain.Exceptions;
using Reviews.Domain.ValueObjects;

namespace Reviews.Tests;

public class DomainTests
{
    private static readonly Guid Customer = Guid.NewGuid();

    private static Review NewReview(int rating = 5) =>
        new(1, "Еспресо-машина", new Author(Customer, "Влад"), new Rating(rating), "Гарна машина");

    [Fact]
    public void Rating_out_of_range_throws_domain_exception_without_touching_any_database()
    {
        Assert.Throws<DomainException>(() => new Rating(10));
        Assert.Throws<DomainException>(() => new Rating(0));
    }

    [Fact]
    public void Value_objects_are_compared_by_value()
    {
        Assert.Equal(new Rating(4), new Rating(4));
        Assert.NotEqual(new Rating(4), new Rating(5));
        Assert.Equal(new Author(Customer, "Влад"), new Author(Customer, " Влад "));
        Assert.Equal(new Rating(3).GetHashCode(), new Rating(3).GetHashCode());
    }

    [Fact]
    public void Author_requires_customer_and_name()
    {
        Assert.Throws<DomainException>(() => new Author(Guid.Empty, "Влад"));
        Assert.Throws<DomainException>(() => new Author(Customer, "  "));
    }

    [Fact]
    public void New_review_is_unpublished_with_version_one_and_generated_id()
    {
        var review = NewReview();

        Assert.NotEqual(ObjectId.Empty, review.Id);
        Assert.Equal(1, review.Version);
        Assert.False(review.IsPublished);
        Assert.Null(review.UpdatedAt);
    }

    [Theory]
    [InlineData(0, "товар", "текст")]
    [InlineData(1, "", "текст")]
    [InlineData(1, "товар", " ")]
    public void Review_constructor_validates_input(int productId, string productName, string text)
    {
        Assert.Throws<DomainException>(() =>
            new Review(productId, productName, new Author(Customer, "Влад"), new Rating(5), text));
    }

    [Fact]
    public void Edit_changes_rating_and_text_and_touches_the_entity()
    {
        var review = NewReview();

        review.Edit(new Rating(2), "  Передумав  ");

        Assert.Equal(2, review.Rating.Value);
        Assert.Equal("Передумав", review.Text);
        Assert.NotNull(review.UpdatedAt);
    }

    [Fact]
    public void Comments_are_added_to_the_nested_collection_only_through_the_method()
    {
        var review = NewReview();

        review.AddComment(Guid.NewGuid(), "Дякую за відгук");

        Assert.Single(review.Comments);
        Assert.Throws<DomainException>(() => review.AddComment(Guid.NewGuid(), ""));
        Assert.Throws<DomainException>(() => review.AddComment(Guid.Empty, "текст"));
    }

    [Fact]
    public void Review_cannot_be_published_twice()
    {
        var review = NewReview();
        review.Publish();

        Assert.True(review.IsPublished);
        Assert.Throws<DomainException>(review.Publish);
    }

    [Fact]
    public void BumpVersion_increments_version()
    {
        var review = NewReview();
        review.BumpVersion();
        Assert.Equal(2, review.Version);
    }

    [Fact]
    public void ProductStats_recalculates_and_rounds_average()
    {
        var stats = new ProductStats(1, "Еспресо-машина");

        stats.Recalculate(3, 4.3333333);

        Assert.Equal(3, stats.ReviewCount);
        Assert.Equal(4.33, stats.AverageRating);

        stats.Recalculate(0, 0);
        Assert.Equal(0, stats.AverageRating);
    }
}
