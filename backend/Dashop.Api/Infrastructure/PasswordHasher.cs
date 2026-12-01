namespace Dashop.Api.Infrastructure;

/// <summary>Hashes passwords with BCrypt (one-way, salted).</summary>
public sealed class PasswordHasher : IPasswordHasher
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password);

    public bool Verify(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);
}
