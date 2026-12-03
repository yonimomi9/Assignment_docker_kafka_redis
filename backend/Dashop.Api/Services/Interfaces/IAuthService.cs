using Dashop.Api.Dtos;

namespace Dashop.Api.Services.Interfaces;

public interface IAuthService
{
    /// <summary>Returns null when the email or password is wrong.</summary>
    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default);
}
