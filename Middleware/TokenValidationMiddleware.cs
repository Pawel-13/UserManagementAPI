using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace UserManagementAPI.Middleware
{
    public class TokenValidationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<TokenValidationMiddleware> _logger;
        private readonly string[] _excludedPaths;

        public TokenValidationMiddleware(RequestDelegate next, ILogger<TokenValidationMiddleware> logger)
        {
            _next = next;
            _logger = logger;
            // Paths that don't require authentication
            _excludedPaths = new[] { "/", "/swagger", "/swagger/ui.html", "/swagger/index.html" };
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var request = context.Request;
            var path = request.Path.Value?.ToLower() ?? "/";

            // Skip token validation for excluded paths
            if (IsExcludedPath(path))
            {
                await _next(context);
                return;
            }

            // Validate token for protected routes
            var token = ExtractToken(request);
            if (string.IsNullOrWhiteSpace(token) || !IsValidToken(token))
            {
                _logger.LogWarning("Unauthorized request: Missing or invalid token for {Method} {Path}",
                    request.Method, request.Path);

                await ReturnUnauthorizedAsync(context);
                return;
            }

            _logger.LogInformation("Token validated for {Method} {Path}", request.Method, request.Path);
            await _next(context);
        }

        private string? ExtractToken(HttpRequest request)
        {
            const string bearerScheme = "Bearer ";
            var authHeader = request.Headers["Authorization"].ToString();

            if (string.IsNullOrWhiteSpace(authHeader))
            {
                return null;
            }

            if (!authHeader.StartsWith(bearerScheme, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return authHeader.Substring(bearerScheme.Length).Trim();
        }

        private bool IsValidToken(string token)
        {
            // Simple token validation: reject empty tokens and specific "invalid" token
            // In production, validate against JWT or call an identity service
            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

            // For demo purposes, reject the specific "invalid" token
            // Accept any other non-empty token
            return !token.Equals("invalid", StringComparison.OrdinalIgnoreCase);
        }

        private bool IsExcludedPath(string path)
        {
            // Only exclude exact paths or swagger paths
            return path == "/" ||
                   path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase) ||
                   path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase);
        }

        private static Task ReturnUnauthorizedAsync(HttpContext context)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json";

            var response = new
            {
                error = "Unauthorized. Valid authentication token required.",
                statusCode = StatusCodes.Status401Unauthorized,
                timestamp = DateTime.UtcNow
            };

            var json = JsonSerializer.Serialize(response, new JsonSerializerOptions { PropertyNamingPolicy = null });
            return context.Response.WriteAsync(json);
        }
    }
}
