using Dashop.Api.Dtos;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Dashop.Api.Services.Interfaces;

namespace Dashop.Api.Services;

public sealed class MessageService : IMessageService
{
    private readonly IMessageRepository _messages;
    private readonly TimeProvider _time;
    private readonly ILogger<MessageService> _logger;

    public MessageService(IMessageRepository messages, TimeProvider time, ILogger<MessageService> logger)
    {
        _messages = messages;
        _time = time;
        _logger = logger;
    }

    public async Task WriteAsync(MessageType type, string text, CancellationToken ct = default)
    {
        try
        {
            var now = _time.GetUtcNow();
            await _messages.AddAsync(id => new Message(id, type, text, now), ct);
        }
        catch (Exception ex)
        {
            // On purpose: the main action (a release, a new user, ...) already succeeded. A board message is extra,
            // so a problem here is logged and never passed on to the caller.
            _logger.LogWarning(ex, "Could not write the board message {Type}: {Text}", type, text);
        }
    }

    public async Task<IReadOnlyList<MessageDto>> GetLatestAsync(int limit, CancellationToken ct = default) =>
        (await _messages.GetLatestAsync(limit, ct)).Select(MessageDto.From).ToList();
}
