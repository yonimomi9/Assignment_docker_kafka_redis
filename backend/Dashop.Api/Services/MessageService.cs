using Dashop.Api.Dtos;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Dashop.Api.Services.Interfaces;

namespace Dashop.Api.Services;

public sealed class MessageService : IMessageService
{
    private readonly IMessageRepository _messages;

    public MessageService(IMessageRepository messages)
    {
        _messages = messages;
    }

    public async Task<IReadOnlyList<MessageDto>> GetLatestAsync(int limit, CancellationToken ct = default) =>
        (await _messages.GetLatestAsync(limit, ct)).Select(MessageDto.From).ToList();
}
