namespace Dashop.Api.Dtos;

public sealed record LoginResponse(string Token, DateTimeOffset ExpiresAt, UserDto User);
