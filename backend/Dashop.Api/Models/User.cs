using System.Text.Json.Serialization;

namespace Dashop.Api.Models;

/// <summary>A person who can log in. Stored in users.json.</summary>
public sealed class User
{
    [JsonConstructor]
    public User(
        int id,
        string username,
        string firstName,
        string lastName,
        string email,
        string passwordHash,
        List<string> roles,
        List<string> segments)
    {
        Id = id;
        Username = username;
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        PasswordHash = passwordHash;
        Roles = roles;
        Segments = segments;
    }

    public int Id { get; private set; }
    public string Username { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public List<string> Roles { get; private set; }
    public List<string> Segments { get; private set; }

    public bool HasRole(string role) =>
        Roles.Contains(role, StringComparer.OrdinalIgnoreCase);
}
