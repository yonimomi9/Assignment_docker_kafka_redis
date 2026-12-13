using Dashop.Api.Dtos;
using Dashop.Api.Models;

namespace Dashop.Api.Services.Interfaces;

/// <summary>The Message board. Read-only.</summary>
public interface IMessageService
{
    public const int DefaultLimit = 50;
    public const int MaxLimit = 100;

    /// <summary>The newest messages first, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<MessageDto>> GetLatestAsync(int limit, CancellationToken ct = default);
}
