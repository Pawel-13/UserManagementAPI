using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace UserManagementAPI.Middleware
{
    public class ErrorHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ErrorHandlingMiddleware> _logger;
        private readonly bool _isDevelopment;

        public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger, IWebHostEnvironment env)
        {
            _next = next;
            _logger = logger;
            _isDevelopment = env.IsDevelopment();
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);

                // Handle 404 responses (route not found)
                if (context.Response.StatusCode == StatusCodes.Status404NotFound &&
                    context.Response.ContentLength == null)
                {
                    await HandleNotFoundAsync(context);
                }
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex);
            }
        }

        private static Task HandleNotFoundAsync(HttpContext context)
        {
            context.Response.ContentType = "application/json";
            var response = new
            {
                error = "The requested resource was not found.",
                statusCode = StatusCodes.Status404NotFound,
                timestamp = DateTime.UtcNow
            };

            var json = JsonSerializer.Serialize(response, new JsonSerializerOptions { PropertyNamingPolicy = null });
            return context.Response.WriteAsync(json);
        }

        private Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            _logger.LogError(exception, "Unhandled exception: {ExceptionType} - {ExceptionMessage}",
                exception.GetType().Name, exception.Message);

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;

            var response = new
            {
                error = "An internal server error occurred.",
                statusCode = StatusCodes.Status500InternalServerError,
                detail = _isDevelopment ? exception.Message : null,
                exceptionType = _isDevelopment ? exception.GetType().Name : null,
                timestamp = DateTime.UtcNow
            };

            var json = JsonSerializer.Serialize(response, new JsonSerializerOptions { PropertyNamingPolicy = null });
            return context.Response.WriteAsync(json);
        }
    }
}
