using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace Manuplan.NotificationAndTask.Middleware
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate               _next;
        private readonly ILogger<ExceptionMiddleware>  _logger;

        public ExceptionMiddleware(
            RequestDelegate              next,
            ILogger<ExceptionMiddleware> logger)
        {
            _next   = next;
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
                _logger.LogError(ex,
                    "Unhandled exception at {Method} {Path}",
                    context.Request.Method,
                    context.Request.Path);
                await HandleExceptionAsync(context, ex);
            }
        }

        private static async Task HandleExceptionAsync(HttpContext context, Exception ex)
        {
            context.Response.ContentType = "application/problem+json";
            context.Response.StatusCode  = (int)HttpStatusCode.InternalServerError;

            var problem = new ProblemDetails
            {
                Title    = "An unexpected error occurred.",
                Detail   = ex.Message,
                Status   = (int)HttpStatusCode.InternalServerError,
                Instance = context.Request.Path
            };

            var options = new JsonSerializerOptions
                { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            await context.Response.WriteAsync(JsonSerializer.Serialize(problem, options));
        }
    }
}
