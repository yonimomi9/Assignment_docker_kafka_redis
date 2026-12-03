using Dashop.Api.Models;

namespace Dashop.Api.Dtos;

/// <summary>What the API shows about a user. Never includes the password hash.</summary>
public sealed record UserDto(
    int Id,
    string Username,
    string FirstName,
    string LastName,
    string Email,
    IReadOnlyList<string> Roles)
{
    public static UserDto From(User user) =>
        new(user.Id, user.Username, user.FirstName, user.LastName, user.Email, user.Roles);
}
