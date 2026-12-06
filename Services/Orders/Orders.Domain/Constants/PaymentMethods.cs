namespace Orders.Domain.Constants;

public static class PaymentMethods
{
    public const string Card = "Card";
    public const string Cash = "Cash";
    public const string Transfer = "Transfer";

    public static readonly IReadOnlyList<string> All = new[] { Card, Cash, Transfer };

    public static bool IsKnown(string? method) =>
        All.Contains(method, StringComparer.OrdinalIgnoreCase);
}
