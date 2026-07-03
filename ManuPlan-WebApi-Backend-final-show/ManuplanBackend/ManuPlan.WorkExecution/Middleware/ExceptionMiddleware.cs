using System.Net;
using System.Text.Json;
using ManuPlan.WorkExecution.Helpers;

namespace ManuPlan.WorkExecution.Middleware
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;

        public ExceptionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (DuplicateEntryException ex)
            {
                await HandleExceptionAsync(
                    context,
                    HttpStatusCode.Conflict,
                    "DUPLICATE_ENTRY",
                    ex.Message);
            }
            catch (BusinessRuleException ex)
            {
                await HandleExceptionAsync(
                    context,
                    HttpStatusCode.UnprocessableEntity,
                    "BUSINESS_RULE_VIOLATION",
                    ex.Message);
            }
            catch (ServiceUnavailableException ex)
            {
                await HandleExceptionAsync(
                    context,
                    HttpStatusCode.ServiceUnavailable,
                    "SERVICE_UNAVAILABLE",
                    ex.Message);
            }
            catch (ConflictException ex)
            {
                await HandleExceptionAsync(
                    context,
                    HttpStatusCode.Conflict,
                    "SCHEDULE_CONFLICT",
                    ex.Message);
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(
                    context,
                    HttpStatusCode.InternalServerError,
                    "INTERNAL_SERVER_ERROR",
                    "UNRECOGNIZED_ERROR");
            }
        }

        private static async Task HandleExceptionAsync(HttpContext context, HttpStatusCode statusCode, string errorCode, string message)
        {
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)statusCode;

            var response = new ErrorResponse
            {
                StatusCode = (int)statusCode,
                ErrorCode = errorCode,
                Message = message,
                Timestamp = DateTime.UtcNow
            };

            var json = JsonSerializer.Serialize(response);
            await context.Response.WriteAsync(json);
        }
    }
}
