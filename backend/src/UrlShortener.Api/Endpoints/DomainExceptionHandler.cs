using UrlShortener.Api.Domain;
using Microsoft.AspNetCore.Diagnostics;

namespace UrlShortener.Api.Endpoints;

/// <summary>Turns domain errors into ProblemDetails responses.</summary>
public sealed class DomainExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            CodeTakenException => (StatusCodes.Status409Conflict, "Conflict"),
            LinkOffException => (StatusCodes.Status410Gone, "Gone"),
            DomainException => (StatusCodes.Status400BadRequest, "Invalid request"),
            BadHttpRequestException bad => (bad.StatusCode, "Bad request"),
            _ => (0, ""),
        };
        if (status == 0)
        {
            return false;
        }

        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Status = status, Title = title, Detail = DetailFor(exception) },
        });
    }

    // The framework message for a bad body names internal types. Say something plain instead.
    private static string DetailFor(Exception e) =>
        e is BadHttpRequestException ? "The request body is missing or is not valid JSON for this endpoint." : e.Message;
}
