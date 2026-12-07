using Fancy3DBay.Application;
using Fancy3DBay.Domain;
using Microsoft.AspNetCore.Diagnostics;

namespace Fancy3DBay.Api;

/// <summary>Maps expected application failures to problem details; anything else stays a 500.</summary>
internal sealed class ApiExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            InvalidRequestException => (StatusCodes.Status400BadRequest, "Invalid request"),
            FileTooLargeException => (StatusCodes.Status413PayloadTooLarge, "File too large"),
            DomainException or PersistenceConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            BadHttpRequestException bad => (bad.StatusCode, "Bad request"),
            _ => (0, string.Empty),
        };

        if (status == 0)
        {
            return false;
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = exception.Message },
        });
    }
}
