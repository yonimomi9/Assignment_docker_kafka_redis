namespace Dashop.Api.Services;

/// <summary>The thing asked for does not exist. ExceptionHandlingMiddleware turns it into a 404 ProblemDetails.</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>
/// The request is valid but breaks a rule of the current data (duplicate email, last Admin, ...).
/// ExceptionHandlingMiddleware turns it into a 409 ProblemDetails.
/// </summary>
public sealed class ConflictException(string message) : Exception(message);
