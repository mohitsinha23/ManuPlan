using System.Net;
using System.Text.Json;
using ManuPlan.ProductBOM.Helpers;

namespace ManuPlan.ProductBOM.Middleware
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionMiddleware> _logger;

        public ExceptionMiddleware(
            RequestDelegate next,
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
                
                var status = ex switch
                {
                    NotFoundException   => HttpStatusCode.NotFound,    // 404
                    ConflictException   => HttpStatusCode.Conflict,    // 409
                    ValidationException => HttpStatusCode.BadRequest,  // 400
                    _                   => HttpStatusCode.InternalServerError // 500
                };

                if (status == HttpStatusCode.InternalServerError)
                    _logger.LogError(ex, "Unhandled exception at {Method} {Path}",
                        context.Request.Method, context.Request.Path);
                else
                    _logger.LogWarning("{Status} at {Method} {Path}: {Message}",
                        (int)status, context.Request.Method, context.Request.Path, ex.Message);

                await HandleExceptionAsync(context, status, ex.Message);
            }
        }

        private static async Task HandleExceptionAsync(HttpContext context, HttpStatusCode status, string message)
        {
            context.Response.ContentType = "application/json";
            context.Response.StatusCode  = (int)status;

            // Same shape the controllers' ApiResponse.FailResponse returned,
            // so the frontend keeps reading error.message exactly as before.
            var response = new
            {
                success = false,
                message = message,
                errors  = (object?)null,
                data    = (object?)null
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
    }
}
