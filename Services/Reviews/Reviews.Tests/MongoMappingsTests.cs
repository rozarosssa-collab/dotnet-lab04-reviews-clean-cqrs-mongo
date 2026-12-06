using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using Reviews.Domain.Entities;
using Reviews.Domain.ValueObjects;
using Reviews.Infrastructure.Persistence;

namespace Reviews.Tests;

/// <summary>Структура документа перевіряється без сервера: лише серіалізація BsonClassMap.</summary>
public class MongoMappingsTests
{
    public MongoMappingsTests() => MongoMappings.Register();

    private static Review SampleReview()
    {
        var review = new Review(1, "Еспресо-машина", new Author(Guid.NewGuid(), "Влад"), new Rating(5),
            "Гарна машина", isVerifiedPurchase: true);
        review.AddComment(Guid.NewGuid(), "Дякую за відгук");
        review.Publish();
        return review;
    }

    [Fact]
    public void Document_has_the_lab01_structure_without_dotnet_leaks()
    {
        var doc = SampleReview().ToBsonDocument();

        var names = doc.Names.ToList();
        Assert.Contains("_id", names);
        Assert.All(names, n => Assert.True(n == "_id" || char.IsLower(n[0]), $"field '{n}' is not camelCase"));
        Assert.DoesNotContain("_comments", names);
        Assert.DoesNotContain("_t", names);
        Assert.DoesNotContain("id", names);

        Assert.IsType<BsonObjectId>(doc["_id"]);
        Assert.Equal(1, doc["productId"].AsInt32);
        Assert.Equal(1, doc["version"].AsInt32);
        Assert.True(doc["isPublished"].AsBoolean);

        var author = doc["author"].AsBsonDocument;
        Assert.Equal(new[] { "customerId", "displayName" }, author.Names);
        Assert.Equal(BsonBinarySubType.UuidStandard, author["customerId"].AsBsonBinaryData.SubType);

        Assert.Equal(5, doc["rating"].AsBsonDocument["value"].AsInt32);

        var comment = doc["comments"].AsBsonArray.Single().AsBsonDocument;
        Assert.Equal(new[] { "customerId", "text", "createdAt" }, comment.Names);
    }

    [Fact]
    public void Null_updatedAt_is_not_written()
    {
        var review = new Review(1, "Товар", new Author(Guid.NewGuid(), "Влад"), new Rating(3), "текст");

        Assert.False(review.ToBsonDocument().Contains("updatedAt"));
    }

    [Fact]
    public void Round_trip_restores_private_state_value_objects_and_comments()
    {
        var original = SampleReview();

        var restored = BsonSerializer.Deserialize<Review>(original.ToBsonDocument());

        Assert.Equal(original.Id, restored.Id);
        Assert.Equal(original.Version, restored.Version);
        Assert.Equal(original.Author, restored.Author);
        Assert.Equal(original.Rating, restored.Rating);
        Assert.True(restored.IsPublished);
        Assert.True(restored.IsVerifiedPurchase);
        Assert.Equal(original.Comments.Single().Text, restored.Comments.Single().Text);
    }

    [Fact]
    public void Documents_with_extra_fields_still_deserialize()
    {
        var doc = SampleReview().ToBsonDocument();
        doc["sourceChannel"] = "mobile";

        var restored = BsonSerializer.Deserialize<Review>(doc);

        Assert.Equal("Еспресо-машина", restored.ProductName);
    }

    [Fact]
    public void Register_can_be_called_repeatedly()
    {
        MongoMappings.Register();
        MongoMappings.Register();
    }
}
