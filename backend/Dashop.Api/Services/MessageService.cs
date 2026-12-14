using Dashop.Api.Dtos;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Dashop.Api.Services.Interfaces;

namespace Dashop.Api.Services;

public sealed class MessageService : IMessageService
{
    private readonly IMessageRepository _messages;
    private readonly TimeProvider _time;

    public MessageService(IMessageRepository messages, TimeProvider time)
    {
        _messages = messages;
        _time = time;
    }

    public async Task<IReadOnlyList<MessageDto>> GetLatestAsync(int limit, CancellationToken ct = default) =>
        (await _messages.GetLatestAsync(limit, ct)).Select(MessageDto.From).ToList();

    public async Task<MessageDto> GetByIdAsync(int id, CancellationToken ct = default) =>
        MessageDto.From(await _messages.GetByIdAsync(id, ct) ?? throw NotFound(id));

    public async Task<MessageDto> CreateAsync(SaveMessageRequest request, CancellationToken ct = default)
    {
        var message = Message.CreateNew(TypeOf(request), request.Text, _time.GetUtcNow());
        return MessageDto.From(await _messages.AddAsync(message, ct));
    }

    public async Task<MessageDto> UpdateAsync(int id, SaveMessageRequest request, CancellationToken ct = default)
    {
        var message = await _messages.GetByIdAsync(id, ct) ?? throw NotFound(id);
        message.Update(TypeOf(request), request.Text);
        if (!await _messages.UpdateAsync(message, ct))
        {
            throw NotFound(id); // removed by someone else in the meantime
        }

        return MessageDto.From(message);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        if (!await _messages.DeleteAsync(id, ct))
        {
            throw NotFound(id);
        }
    }

    // The request validation already allows only the enum's own names.
    private static MessageType TypeOf(SaveMessageRequest request) => Enum.Parse<MessageType>(request.Type!);

    private static NotFoundException NotFound(int id) => new($"There is no message with id {id}.");
}
