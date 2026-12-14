using Dashop.Api.Infrastructure;
using Dashop.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Dashop.Api.Middleware;

/// <summary>Catches any unhandled error and answers with an RFC 7807 ProblemDetails body.</summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (NotFoundException ex) when (!context.Response.HasStarted)
        {
            await WriteProblemAsync(context, StatusCodes.Status404NotFound, "Not found.", ex.Message);
        }
        catch (ConflictException ex) when (!context.Response.HasStarted)
        {
            await WriteProblemAsync(context, StatusCodes.Status409Conflict, "Conflict.", ex.Message);
        }
        catch (DuplicateValueException ex) when (!context.Response.HasStarted)
        {
            await WriteProblemAsync(context, StatusCodes.Status409Conflict, "Conflict.", ex.Message);
        }
        catch (KafkaUnavailableException ex) when (!context.Response.HasStarted)
        {
            _logger.LogWarning(ex.InnerException, "Kafka did not confirm the message for {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status503ServiceUnavailable, "Service unavailable.", ex.Message);
        }
        catch (RedisUnavailableException ex) when (!context.Response.HasStarted)
        {
            _logger.LogWarning(ex.InnerException, "Redis did not answer for {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status503ServiceUnavailable, "Service unavailable.", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);

            if (context.Response.HasStarted)
            {
                throw;
            }

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred.",
                Instance = context.Request.Path
            };

            context.Response.Clear();
            context.Response.StatusCode = problem.Status.Value;
            await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
        }
    }

    /// <summary>Expected errors (404, 409, 503): the message is meant for the user, so it goes into "detail".</summary>
    private static async Task WriteProblemAsync(HttpContext context, int status, string title, string detail)
    {
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail, Instance = context.Request.Path };
        context.Response.Clear();
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
    }
}
