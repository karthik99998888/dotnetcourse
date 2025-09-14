using System.Diagnostics;
using System.Text;

namespace UserManagementAPI.Middleware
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
            var requestId = Guid.NewGuid().ToString("N")[..8];
            
            // Log incoming request
            await LogRequestAsync(context, requestId);

            // Capture the original response body stream
            var originalResponseBodyStream = context.Response.Body;
            
            using var responseBodyStream = new MemoryStream();
            context.Response.Body = responseBodyStream;

            try
            {
                // Call the next middleware in the pipeline
                await _next(context);
            }
            finally
            {
                stopwatch.Stop();
                
                // Log outgoing response
                await LogResponseAsync(context, requestId, stopwatch.ElapsedMilliseconds);

                // Copy the response body back to the original stream
                responseBodyStream.Seek(0, SeekOrigin.Begin);
                await responseBodyStream.CopyToAsync(originalResponseBodyStream);
                context.Response.Body = originalResponseBodyStream;
            }
        }

        private async Task LogRequestAsync(HttpContext context, string requestId)
        {
            try
            {
                var request = context.Request;
                
                // Read request body if present
                string requestBody = string.Empty;
                if (request.ContentLength > 0 && request.Body.CanRead)
                {
                    request.EnableBuffering();
                    var buffer = new byte[request.ContentLength.Value];
                    await request.Body.ReadAsync(buffer, 0, buffer.Length);
                    requestBody = Encoding.UTF8.GetString(buffer);
                    request.Body.Position = 0; // Reset position for next middleware
                }

                var logData = new
                {
                    RequestId = requestId,
                    Timestamp = DateTime.UtcNow,
                    Method = request.Method,
                    Path = request.Path.Value,
                    QueryString = request.QueryString.Value,
                    Headers = request.Headers.ToDictionary(h => h.Key, h => string.Join(", ", h.Value)),
                    ContentType = request.ContentType,
                    ContentLength = request.ContentLength,
                    Body = ShouldLogBody(request) ? requestBody : "[BODY_OMITTED]",
                    UserAgent = request.Headers.UserAgent.ToString(),
                    RemoteIpAddress = context.Connection.RemoteIpAddress?.ToString()
                };

                _logger.LogInformation("Incoming Request {@RequestData}", logData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error logging request for RequestId: {RequestId}", requestId);
            }
        }

        private async Task LogResponseAsync(HttpContext context, string requestId, long elapsedMs)
        {
            try
            {
                var response = context.Response;
                
                // Read response body
                string responseBody = string.Empty;
                if (response.Body is MemoryStream memoryStream)
                {
                    memoryStream.Seek(0, SeekOrigin.Begin);
                    responseBody = await new StreamReader(memoryStream).ReadToEndAsync();
                    memoryStream.Seek(0, SeekOrigin.Begin);
                }

                var logData = new
                {
                    RequestId = requestId,
                    Timestamp = DateTime.UtcNow,
                    StatusCode = response.StatusCode,
                    StatusDescription = GetStatusDescription(response.StatusCode),
                    Headers = response.Headers.ToDictionary(h => h.Key, h => string.Join(", ", h.Value)),
                    ContentType = response.ContentType,
                    ContentLength = response.ContentLength ?? responseBody.Length,
                    Body = ShouldLogResponseBody(response) ? responseBody : "[BODY_OMITTED]",
                    ElapsedMilliseconds = elapsedMs
                };

                var logLevel = response.StatusCode >= 400 ? LogLevel.Warning : LogLevel.Information;
                _logger.Log(logLevel, "Outgoing Response {@ResponseData}", logData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error logging response for RequestId: {RequestId}", requestId);
            }
        }

        private static bool ShouldLogBody(HttpRequest request)
        {
            // Don't log binary content or very large payloads
            if (request.ContentType == null) return false;
            
            var contentType = request.ContentType.ToLowerInvariant();
            if (contentType.Contains("multipart") || 
                contentType.Contains("image") || 
                contentType.Contains("video") ||
                contentType.Contains("audio") ||
                contentType.Contains("application/octet-stream"))
            {
                return false;
            }

            return request.ContentLength <= 10240; // 10KB limit
        }

        private static bool ShouldLogResponseBody(HttpResponse response)
        {
            // Don't log binary content or very large responses
            if (response.ContentType == null) return false;
            
            var contentType = response.ContentType.ToLowerInvariant();
            if (contentType.Contains("image") || 
                contentType.Contains("video") ||
                contentType.Contains("audio") ||
                contentType.Contains("application/octet-stream"))
            {
                return false;
            }

            return (response.ContentLength ?? 0) <= 10240; // 10KB limit
        }

        private static string GetStatusDescription(int statusCode)
        {
            return statusCode switch
            {
                200 => "OK",
                201 => "Created",
                204 => "No Content",
                400 => "Bad Request",
                401 => "Unauthorized",
                403 => "Forbidden",
                404 => "Not Found",
                409 => "Conflict",
                500 => "Internal Server Error",
                _ => "Unknown"
            };
        }
    }
}
