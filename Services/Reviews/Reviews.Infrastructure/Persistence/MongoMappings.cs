using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using Reviews.Domain.Common;
using Reviews.Domain.Entities;
using Reviews.Domain.ValueObjects;

namespace Reviews.Infrastructure.Persistence;

/// <summary>
/// Весь BSON-мапінг живе тут, а не атрибутами в доменних класах: домен не знає про спосіб зберігання.
/// Реєструється один раз до першого звернення до бази.
/// </summary>
public static class MongoMappings
{
    private static readonly object Gate = new();
    private static bool _registered;

    public static void Register()
    {
        lock (Gate)
        {
            if (_registered) return;

            // Guid зберігається як binData підтипу 4 — так само, як UUID() у mongosh (db/p3)
            BsonSerializer.TryRegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));

            ConventionRegistry.Register("reviews-conventions",
                new ConventionPack
                {
                    new CamelCaseElementNameConvention(),     // camelCase, як у документах з Лаб. 01
                    new IgnoreExtraElementsConvention(true),  // документи можуть мати додаткові поля
                    new IgnoreIfNullConvention(true)          // порожній updatedAt не потрапляє в документ
                },
                _ => true);

            // об'єкти-значення відновлюються через конструктор, тому валідація не обходиться;
            // імена елементів задано явно, бо конвенція camelCase діє лише на AutoMap
            BsonClassMap.RegisterClassMap<Rating>(cm =>
            {
                cm.MapProperty(r => r.Value).SetElementName("value");
                cm.MapCreator(r => new Rating(r.Value));
            });

            BsonClassMap.RegisterClassMap<Author>(cm =>
            {
                cm.MapProperty(a => a.CustomerId).SetElementName("customerId");
                cm.MapProperty(a => a.DisplayName).SetElementName("displayName");
                cm.MapCreator(a => new Author(a.CustomerId, a.DisplayName));
            });

            BsonClassMap.RegisterClassMap<Comment>(cm =>
            {
                cm.AutoMap();
                cm.MapCreator(c => new Comment(c.CustomerId, c.Text, c.CreatedAt));
            });

            // члени BaseEntity мапляться на самому базовому класі: Id → _id, версія, дати
            BsonClassMap.RegisterClassMap<BaseEntity>(cm => cm.AutoMap());

            BsonClassMap.RegisterClassMap<Review>(cm =>
            {
                cm.AutoMap();
                cm.MapField("_comments").SetElementName("comments");   // приватне поле колекції
            });

            BsonClassMap.RegisterClassMap<ProductStats>(cm => cm.AutoMap());

            _registered = true;
        }
    }
}
