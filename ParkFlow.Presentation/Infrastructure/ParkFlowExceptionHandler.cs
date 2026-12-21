using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ParkFlow.Domain.Exceptions;

namespace ParkFlow.Presentation.Infrastructure;

/// <summary>İş hatalarını HTTP durum kodlarına çevirir. Beklenmeyen hatalar varsayılan 500'e düşer.</summary>
public class ParkFlowExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        int? status = exception switch
        {
            ValidationException => StatusCodes.Status400BadRequest,
            UnauthenticatedException => StatusCodes.Status401Unauthorized,
            AccessDeniedException => StatusCodes.Status403Forbidden,
            NotFoundException => StatusCodes.Status404NotFound,
            ConflictException => StatusCodes.Status409Conflict,
            _ => null
        };
        if (status is null) return false;

        httpContext.Response.StatusCode = status.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails { Status = status, Detail = exception.Message }
        });
    }
}
