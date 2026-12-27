using AddressManagement.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AddressManagement.Api.ErrorHandling;

/// <summary>
/// Translates known exceptions into Problem Details (RFC 7807). Unknown exceptions
/// are left to the framework, which logs them and answers 500 without internal details.
/// </summary>
internal sealed class ApiExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        int? statusCode = exception switch
        {
            AddressNotFoundException => StatusCodes.Status404NotFound,
            VersionMismatchException => StatusCodes.Status412PreconditionFailed,
            ConcurrentUpdateException => StatusCodes.Status409Conflict,
            BadHttpRequestException badRequest => badRequest.StatusCode,
            _ => null
        };

        if (statusCode is null)
        {
            return false;
        }

        httpContext.Response.StatusCode = statusCode.Value;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Detail = exception.Message,
                Instance = httpContext.Request.Path
            }
        });
    }
}
