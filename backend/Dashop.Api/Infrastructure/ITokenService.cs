using Dashop.Api.Models;

namespace Dashop.Api.Infrastructure;

public sealed record TokenResult(string Token, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    TokenResult Create(User user);
}
