namespace Dashop.Api.Infrastructure;

/// <summary>
/// The database refused a row because a unique index already has that value.
/// ExceptionHandlingMiddleware turns it into a 409 ProblemDetails.
/// </summary>
public sealed class DuplicateValueException(string message, Exception inner) : Exception(message, inner);
