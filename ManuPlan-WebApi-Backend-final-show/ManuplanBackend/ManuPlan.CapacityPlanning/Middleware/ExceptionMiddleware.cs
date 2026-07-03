using System.Net;
using System.Text.Json;
using ManuPlan.CapacityPlanning.Helpers;

namespace ManuPlan.CapacityPlanning.Middleware
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;

        public ExceptionMiddleware(
            RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(
            HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (NotFoundException ex)
            {
                await HandleExceptionAsync(
                    context,
                    HttpStatusCode.NotFound,
                    "RESOURCE_NOT_FOUND",
                    ex.Message);
            }
            catch (DuplicateEntryException ex)
            {
                await HandleExceptionAsync(
                    context,
                    HttpStatusCode.Conflict,
                    "DUPLICATE_ENTRY",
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
            catch (Exception)
            {
                await HandleExceptionAsync(
                    context,
                    HttpStatusCode.InternalServerError,
                    "INTERNAL_SERVER_ERROR",
                    "An unexpected error occurred. " +
                    "Please try again later.");
            }
        }

        private static async Task HandleExceptionAsync(
            HttpContext context,
            HttpStatusCode statusCode,
            string errorCode,
            string message)
        {
            context.Response.ContentType =
                "application/json";
            context.Response.StatusCode =
                (int)statusCode;

            var response = new ErrorResponse
            {
                StatusCode = (int)statusCode,
                ErrorCode = errorCode,
                Message = message,
                Timestamp = DateTime.UtcNow
            };

            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase
            };

            var json = JsonSerializer.Serialize(
                response, options);

            await context.Response.WriteAsync(json);
        }
    }
}