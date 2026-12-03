using System.ComponentModel.DataAnnotations;
using Dashop.Api.Models;

namespace Dashop.Api.Dtos;

/// <summary>
/// Roles, when sent, must have at least one role and only Admin / Operator. An attribute (not IValidatableObject),
/// so this error is shown together with the other field errors.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class AllowedRolesAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is null)
        {
            return ValidationResult.Success; // not sent: optional
        }

        if (value is not IEnumerable<string> roles || !roles.Any())
        {
            return new ValidationResult("roles must have at least one role.", [context.MemberName!]);
        }

        return roles.All(r => Roles.All.Contains(r))
            ? ValidationResult.Success
            : new ValidationResult($"roles can only be: {string.Join(", ", Roles.All)}.", [context.MemberName!]);
    }
}
