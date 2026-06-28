using System.Net;
using AcceptanceSystem.Domain.Common;
using AcceptanceSystem.Web.Models;
using FluentValidation;

namespace AcceptanceSystem.Web.Middleware;

public class GlobalExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;

    public GlobalExceptionHandlerMiddleware(RequestDelegate next,
        ILogger<GlobalExceptionHandlerMiddleware> logger)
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
        catch (DomainException ex)
        {
            _logger.LogWarning(ex, "Domain rule violation");
            await HandleDomainException(context, ex);
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning(ex, "Validation failed");
            await HandleValidationException(context, ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleUnknownException(context);
        }
    }

    private static async Task HandleDomainException(HttpContext context, DomainException ex)
    {
        context.Response.StatusCode = (int)HttpStatusCode.UnprocessableEntity;
        context.Response.ContentType = "application/json";

        var response = ApiResponse<object>.Fail("DOMAIN_ERROR", ex.Message);
        await context.Response.WriteAsJsonAsync(response);
    }

    private static async Task HandleValidationException(HttpContext context, ValidationException ex)
    {
        context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
        context.Response.ContentType = "application/json";

        var details = ex.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        var response = ApiResponse<object>.Fail("VALIDATION_ERROR", "Validation failed.", details);
        await context.Response.WriteAsJsonAsync(response);
    }

    private static async Task HandleUnknownException(HttpContext context)
    {
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
        context.Response.ContentType = "application/json";

        var response = ApiResponse<object>.Fail("INTERNAL_ERROR", "An internal error occurred.");
        await context.Response.WriteAsJsonAsync(response);
    }
}
