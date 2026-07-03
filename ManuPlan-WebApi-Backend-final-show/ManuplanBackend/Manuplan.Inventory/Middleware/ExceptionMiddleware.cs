// ============================================================
// Middleware/ExceptionMiddleware.cs — Global Error Handler
// ============================================================
// ASP.NET processes every HTTP request through a "pipeline"
// of middleware components. This one sits at the very front
// (registered first in Program.cs) and wraps the entire request
// in a try/catch.
//
// Without this, if any code throws an unhandled exception the
// caller would receive a generic HTML error page, not a JSON error.
// With this, every crash returns a clean, consistent JSON response:
//   { "success": false, "errors": [...], "traceId": "..." }
//
// The traceId is logged too, so you can cross-reference the
// error in logs with the exact request that caused it.
// ============================================================

using System.Text.Json;

namespace ManuPlan.Inventory.Middleware;

public class ExceptionMiddleware
{
    // _next is the "rest of the pipeline" — call it to let the request proceed normally.
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    // InvokeAsync is called automatically by ASP.NET for every HTTP request.
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context); // Pass the request along to controllers/other middleware
        }
        catch (Exception ex)
        {
            // Log full exception details (including stack trace) so we can debug later.
            _logger.LogError(ex, "Unhandled exception for request {TraceId}: {Message}", context.TraceIdentifier, ex.Message);
            await HandleExceptionAsync(context);
        }
    }

    // Builds and writes the standardised 500 JSON error response.
    private static async Task HandleExceptionAsync(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError; // HTTP 500
        context.Response.ContentType = "application/json";

        var response = new
        {
            success = false,
            errors = new[] { new { code = "INTERNAL_ERROR", message = "An unexpected error occurred" } },
            traceId = context.TraceIdentifier // Matches the ID in the server logs for debugging
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}
