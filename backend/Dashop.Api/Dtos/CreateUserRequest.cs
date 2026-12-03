using System.ComponentModel.DataAnnotations;

namespace Dashop.Api.Dtos;

/// <summary>Body of POST /api/users. New users get Operator when no roles are sent. The password comes from configuration.</summary>
public sealed class CreateUserRequest
{
    [Required(ErrorMessage = "username is required.")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "username must have 3 to 30 characters.")]
    [RegularExpression(@"^\s*[A-Za-z0-9._-]+\s*$", ErrorMessage = "username can have only letters, digits, dot, dash and underscore.")]
    public string Username { get; init; } = string.Empty;

    [Required(ErrorMessage = "firstName is required.")]
    [StringLength(50, ErrorMessage = "firstName can have at most 50 characters.")]
    public string FirstName { get; init; } = string.Empty;

    [Required(ErrorMessage = "lastName is required.")]
    [StringLength(50, ErrorMessage = "lastName can have at most 50 characters.")]
    public string LastName { get; init; } = string.Empty;

    [Required(ErrorMessage = "email is required.")]
    [StringLength(100, ErrorMessage = "email can have at most 100 characters.")]
    [EmailAddress(ErrorMessage = "email is not a valid email address.")]
    public string Email { get; init; } = string.Empty;

    /// <summary>Optional (the dialog in the design has no roles field). When sent: at least one, only Admin / Operator.</summary>
    [AllowedRoles]
    public List<string>? Roles { get; init; }
}
