using DriveVault.Business.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace DriveVault.Api.Middleware;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ProblemDetails problem;

        switch (exception)
        {
            case ValidationException validationEx:
                var errors = validationEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

                problem = new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation failed",
                    Type = "https://httpstatuses.com/400",
                    Instance = httpContext.Request.Path
                };
                break;

            case AppException appEx:
                problem = new ProblemDetails
                {
                    Status = appEx.StatusCode,
                    Title = appEx.ErrorCode,
                    Detail = appEx.Message,
                    Type = $"https://httpstatuses.com/{appEx.StatusCode}",
                    Instance = httpContext.Request.Path
                };
                break;

            default:
                logger.LogError(exception, "Unhandled exception while processing {Path}", httpContext.Request.Path);
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "internal_server_error",
                    Detail = "An unexpected error occurred while processing the request.",
                    Type = "https://httpstatuses.com/500",
                    Instance = httpContext.Request.Path
                };
                break;
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
