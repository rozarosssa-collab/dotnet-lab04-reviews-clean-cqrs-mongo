using System.ComponentModel.DataAnnotations;

namespace Orders.Bll.Validation;

/// <summary>Guid.Empty — це «не вказано»: [Required] на значеннєвому типі Guid його не відловлює.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class NotEmptyGuidAttribute : ValidationAttribute
{
    public NotEmptyGuidAttribute() : base("The {0} field must be a non-empty GUID.") { }

    public override bool IsValid(object? value) => value is Guid guid && guid != Guid.Empty;
}
