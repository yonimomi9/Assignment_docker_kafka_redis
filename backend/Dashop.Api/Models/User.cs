using System.Text.Json.Serialization;

namespace Dashop.Api.Models;

/// <summary>A person who can log in. Stored in the MySQL table "users".</summary>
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

    public bool IsAdmin => HasRole(Models.Roles.Admin);

    /// <summary>A new user (the database gives the id). Segments start empty: they are not edited through the API.</summary>
    public static User CreateNew(string username, string firstName, string lastName, string email,
        string passwordHash, IEnumerable<string> roles) =>
        new(0, username.Trim(), firstName.Trim(), lastName.Trim(), email.Trim(), passwordHash, [.. roles], []);

    /// <summary>Changes the fields of the Edit dialog. Roles change only when given. Password and segments stay.</summary>
    public void UpdateDetails(string username, string firstName, string lastName, string email, IEnumerable<string>? roles)
    {
        Username = username.Trim();
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = email.Trim();
        if (roles is not null)
        {
            Roles = [.. roles];
        }
    }

    /// <summary>Same username or email as this user, ignoring upper/lower case and spaces around.</summary>
    public bool HasUsername(string username) =>
        string.Equals(Username, username.Trim(), StringComparison.OrdinalIgnoreCase);

    public bool HasEmail(string email) =>
        string.Equals(Email, email.Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// True when the search text is empty, or when one of the text columns shown in the users table
    /// (Username, First name, Last name) contains it, ignoring upper/lower case.
    /// </summary>
    public bool Matches(string? term)
    {
        var text = term?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return true;
        }

        return Contains(Username, text) || Contains(FirstName, text) || Contains(LastName, text);
    }

    private static bool Contains(string value, string text) =>
        value.Contains(text, StringComparison.OrdinalIgnoreCase);
}
