using Dashop.Api.Dtos;
using Dashop.Api.Models;

namespace Dashop.Api.Services.Interfaces;

/// <summary>The Message board.</summary>
public interface IMessageService
{
    public const int DefaultLimit = 50;
    public const int MaxLimit = 100;

    /// <summary>The newest messages first, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<MessageDto>> GetLatestAsync(int limit, CancellationToken ct = default);

    /// <summary>One message. Unknown id: NotFoundException.</summary>
    Task<MessageDto> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Saves a new message with the current time. Only the newest 200 are kept.</summary>
    Task<MessageDto> CreateAsync(SaveMessageRequest request, CancellationToken ct = default);

    /// <summary>Changes type and text. Unknown id: NotFoundException.</summary>
    Task<MessageDto> UpdateAsync(int id, SaveMessageRequest request, CancellationToken ct = default);

    /// <summary>Removes a message. Unknown id: NotFoundException.</summary>
    Task DeleteAsync(int id, CancellationToken ct = default);
}
