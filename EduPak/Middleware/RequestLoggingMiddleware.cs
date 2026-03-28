using Microsoft.AspNetCore.Http;
using System.Diagnostics;

namespace EduSpark.Middleware
{
    public class RequestLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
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
                await _next(context);
            }
            finally
            {
                stopwatch.Stop();
                
                var statusCode = context.Response.StatusCode;
                var method = request.Method;
                var path = request.Path;
                var queryString = request.QueryString;
                var ipAddress = context.Connection.RemoteIpAddress?.ToString();
                var userAgent = request.Headers["User-Agent"].ToString();
                var userId = context.User?.Identity?.Name ?? "Anonymous";
                
                var logLevel = statusCode >= 500 ? LogLevel.Error :
                               statusCode >= 400 ? LogLevel.Warning : 
                               LogLevel.Information;

                _logger.Log(logLevel, 
                    "Request: {Method} {Path}{QueryString} | Status: {StatusCode} | " +
                    "Duration: {ElapsedMilliseconds}ms | IP: {IpAddress} | " +
                    "User: {UserId} | Agent: {UserAgent}",
                    method, path, queryString, statusCode, 
                    stopwatch.ElapsedMilliseconds, ipAddress, userId, userAgent);
            }
        }
    }
}