using System.Net;
using System.Text.Json;

namespace UserManagementAPI.Middleware
{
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
                var correlationId = context.TraceIdentifier ?? Guid.NewGuid().ToString();
                _logger.LogError(ex, "Unhandled exception occurred. CorrelationId: {CorrelationId}, Path: {Path}, Method: {Method}", 
                    correlationId, context.Request.Path, context.Request.Method);
                await HandleExceptionAsync(context, ex, correlationId);
            }
        }

        private static async Task HandleExceptionAsync(HttpContext context, Exception exception, string correlationId)
        {
            context.Response.ContentType = "application/json";
            
            var response = new StandardErrorResponse();

            switch (exception)
            {
                case ArgumentNullException argNullEx:
                    response.StatusCode = (int)HttpStatusCode.BadRequest;
                    response.Error = "Bad Request";
                    response.Message = "Invalid input: " + argNullEx.Message;
                    response.Details = "One or more required parameters are missing or null";
                    break;
                    
                case ArgumentException argEx:
                    response.StatusCode = (int)HttpStatusCode.BadRequest;
                    response.Error = "Bad Request";
                    response.Message = "Invalid argument: " + argEx.Message;
                    response.Details = "The provided argument does not meet the required criteria";
                    break;
                    
                case InvalidOperationException invOpEx:
                    response.StatusCode = (int)HttpStatusCode.BadRequest;
                    response.Error = "Bad Request";
                    response.Message = invOpEx.Message;
                    response.Details = "The requested operation cannot be performed with the current state";
                    break;
                    
                case KeyNotFoundException keyNotFoundEx:
                    response.StatusCode = (int)HttpStatusCode.NotFound;
                    response.Error = "Not Found";
                    response.Message = "Resource not found: " + keyNotFoundEx.Message;
                    response.Details = "The requested resource does not exist or has been removed";
                    break;
                    
                case UnauthorizedAccessException:
                    response.StatusCode = (int)HttpStatusCode.Unauthorized;
                    response.Error = "Unauthorized";
                    response.Message = "Access denied. Please provide valid authentication credentials.";
                    response.Details = "The request requires valid authentication";
                    break;
                    
                case TimeoutException:
                    response.StatusCode = (int)HttpStatusCode.RequestTimeout;
                    response.Error = "Request Timeout";
                    response.Message = "The request timed out. Please try again.";
                    response.Details = "The server took too long to process the request";
                    break;
                    
                default:
                    response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    response.Error = "Internal Server Error";
                    response.Message = "An internal server error occurred. Please try again later.";
                    response.Details = "An unexpected error occurred while processing your request";
                    break;
            }

            response.CorrelationId = correlationId;
            response.Timestamp = DateTime.UtcNow;
            response.Path = context.Request.Path.Value;

            context.Response.StatusCode = response.StatusCode;
            
            var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            });
            
            await context.Response.WriteAsync(jsonResponse);
        }
    }

    public class StandardErrorResponse
    {
        public int StatusCode { get; set; }
        public string Error { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public string CorrelationId { get; set; } = string.Empty;
        public string? Path { get; set; }
        public DateTime Timestamp { get; set; }
    }

    // Legacy support - keeping for backward compatibility
    public class ErrorResponse
    {
        public int StatusCode { get; set; }
        public string Message { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
