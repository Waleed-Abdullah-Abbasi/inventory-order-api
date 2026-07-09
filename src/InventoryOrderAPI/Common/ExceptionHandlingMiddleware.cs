using System.Net;
using System.Text.Json;

namespace InventoryOrderAPI.Common;

// Catches every unhandled exception once, at the edge, so controllers
// stay free of try/catch blocks and every error response has the same shape.
public class ExceptionHandlingMiddleware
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
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var statusCode = exception is AppException appEx ? appEx.StatusCode : (int)HttpStatusCode.InternalServerError;

        if (statusCode == (int)HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception occurred");
        }

        var response = ApiResponse<object>.Fail(
            statusCode == (int)HttpStatusCode.InternalServerError ? "An unexpected error occurred." : exception.Message
        );

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}
