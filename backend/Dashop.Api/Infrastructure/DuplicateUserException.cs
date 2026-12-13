namespace Dashop.Api.Infrastructure;

/// <summary>
/// The database refused a user because a unique index already has that username or email.
/// ExceptionHandlingMiddleware turns it into a 409 ProblemDetails.
/// </summary>
public sealed class DuplicateUserException(Exception inner)
    : Exception("The username or email is already used by another user.", inner);
