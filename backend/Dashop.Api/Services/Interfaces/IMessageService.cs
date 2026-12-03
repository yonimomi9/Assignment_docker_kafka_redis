using Dashop.Api.Dtos;
using Dashop.Api.Models;

namespace Dashop.Api.Services.Interfaces;

/// <summary>The Message board. Other services call WriteAsync after a real action succeeded.</summary>
public interface IMessageService
{
    public const int DefaultLimit = 50;
    public const int MaxLimit = 100;

    /// <summary>
    /// Saves a board message with the current time. Never throws: a problem is logged and ignored,
    /// so writing a message can never fail the action that caused it.
    /// </summary>
    Task WriteAsync(MessageType type, string text, CancellationToken ct = default);

    /// <summary>The newest messages first, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<MessageDto>> GetLatestAsync(int limit, CancellationToken ct = default);
}
