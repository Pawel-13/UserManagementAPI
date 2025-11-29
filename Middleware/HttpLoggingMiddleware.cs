using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace UserManagementAPI.Middleware
{
    public class HttpLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<HttpLoggingMiddleware> _logger;

        public HttpLoggingMiddleware(RequestDelegate next, ILogger<HttpLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var stopwatch = Stopwatch.StartNew();
            var request = context.Request;

            try
            {
                // Log incoming request
                _logger.LogInformation(
                    "Incoming Request: {Method} {Path}{QueryString}",
                    request.Method,
                    request.Path,
                    request.QueryString
                );

                // Call the next middleware
                await _next(context);

                stopwatch.Stop();

                // Log response details
                _logger.LogInformation(
                    "Response: {Method} {Path} - Status {StatusCode} ({ElapsedMilliseconds}ms)",
                    request.Method,
                    request.Path,
                    context.Response.StatusCode,
                    stopwatch.ElapsedMilliseconds
                );
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(
                    ex,
                    "Request Exception: {Method} {Path} - Duration {ElapsedMilliseconds}ms",
                    request.Method,
                    request.Path,
                    stopwatch.ElapsedMilliseconds
                );
                throw;
            }
        }
    }
}
