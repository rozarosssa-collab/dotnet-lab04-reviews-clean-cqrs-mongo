using FluentValidation;
using MongoDB.Bson;

namespace Reviews.Application.Common.Validation;

public static class ObjectIdRules
{
    /// <summary>Рядок має бути коректним ObjectId (24 шістнадцяткові символи).</summary>
    public static IRuleBuilderOptions<T, string> MustBeObjectId<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(id => ObjectId.TryParse(id, out _))
            .WithMessage("'{PropertyName}' must be a valid ObjectId");
}
