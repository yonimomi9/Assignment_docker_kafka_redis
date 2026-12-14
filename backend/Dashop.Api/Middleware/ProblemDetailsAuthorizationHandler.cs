using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc;

namespace Dashop.Api.Middleware;

/// <summary>
/// Runs after the authorization check of every request. A missing or bad token (401) and a role that says no (403)
/// are answered with ProblemDetails, the same shape as the other errors, instead of an empty body.
/// </summary>
public sealed class ProblemDetailsAuthorizationHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await WriteProblemAsync(context, "You do not have permission to do this.");
            return;
        }

        // Sets 401 and the WWW-Authenticate header when challenged; otherwise runs the endpoint.
        await _default.HandleAsync(next, context, policy, authorizeResult);

        if (authorizeResult.Challenged && !context.Response.HasStarted)
        {
            await WriteProblemAsync(context, "You must log in to do this.");
        }
    }

    private static Task WriteProblemAsync(HttpContext context, string title)
    {
        var problem = new ProblemDetails
        {
            Status = context.Response.StatusCode,
            Title = title,
            Instance = context.Request.Path
        };

        return context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
    }
}
