namespace Dashop.Api.Models;

/// <summary>The role names. Use these constants, never typed strings, in the seeder, in attributes and in checks.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Operator = "Operator";

    /// <summary>The only role names a user can have.</summary>
    public static IReadOnlyList<string> All { get; } = [Admin, Operator];
}
