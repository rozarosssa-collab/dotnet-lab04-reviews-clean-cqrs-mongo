using Catalog.Domain.Entities;

namespace Catalog.Bll.Mapping;

/// <summary>Перетворення ступеня обсмаження між enum і рядком контракту: "", light, medium, dark.</summary>
public static class RoastLevelText
{
    public static readonly IReadOnlyList<string> Allowed = new[] { "light", "medium", "dark" };

    public static string ToText(RoastLevel level)
        => level == RoastLevel.None ? "" : level.ToString().ToLowerInvariant();

    public static bool IsValid(string? text)
        => string.IsNullOrWhiteSpace(text) || Allowed.Contains(text.Trim(), StringComparer.OrdinalIgnoreCase);

    public static RoastLevel Parse(string? text)
        => string.IsNullOrWhiteSpace(text) ? RoastLevel.None : Enum.Parse<RoastLevel>(text.Trim(), true);
}
