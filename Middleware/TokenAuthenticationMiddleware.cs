using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace UserManagementAPI.Middleware
{
    public class TokenAuthenticationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<TokenAuthenticationMiddleware> _logger;
        private readonly IConfiguration _configuration;

        // Endpoints that don't require authentication
        private readonly HashSet<string> _publicEndpoints = new(StringComparer.OrdinalIgnoreCase)
        {
            "/health",
            "/swagger",
            "/swagger/index.html",
            "/swagger/v1/swagger.json"
        };

        public TokenAuthenticationMiddleware(RequestDelegate next, ILogger<TokenAuthenticationMiddleware> logger, IConfiguration configuration)
        {
            _next = next;
            _logger = logger;
            _configuration = configuration;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;
            
            // Skip authentication for public endpoints
            if (IsPublicEndpoint(path))
            {
                await _next(context);
                return;
            }

            // Skip authentication for OPTIONS requests (CORS preflight)
            if (context.Request.Method.Equals("OPTIONS", StringComparison.OrdinalIgnoreCase))
            {
                await _next(context);
                return;
            }

            try
            {
                var token = ExtractToken(context.Request);
                
                if (string.IsNullOrEmpty(token))
                {
                    _logger.LogWarning("Missing authentication token for path: {Path}", path);
                    await WriteUnauthorizedResponse(context, "Missing authentication token");
                    return;
                }

                var principal = await ValidateTokenAsync(token);
                
                if (principal == null)
                {
                    _logger.LogWarning("Invalid authentication token for path: {Path}", path);
                    await WriteUnauthorizedResponse(context, "Invalid authentication token");
                    return;
                }

                // Add user information to the context
                context.User = principal;
                context.Items["UserId"] = principal.FindFirst("sub")?.Value ?? principal.FindFirst("userId")?.Value;
                context.Items["UserEmail"] = principal.FindFirst("email")?.Value;
                context.Items["UserRole"] = principal.FindFirst("role")?.Value ?? "User";

                _logger.LogInformation("User authenticated successfully. UserId: {UserId}, Path: {Path}", 
                    context.Items["UserId"], path);

                await _next(context);
            }
            catch (SecurityTokenExpiredException)
            {
                _logger.LogWarning("Expired authentication token for path: {Path}", path);
                await WriteUnauthorizedResponse(context, "Authentication token has expired");
            }
            catch (SecurityTokenException ex)
            {
                _logger.LogWarning(ex, "Security token validation failed for path: {Path}", path);
                await WriteUnauthorizedResponse(context, "Invalid authentication token");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during authentication for path: {Path}", path);
                await WriteUnauthorizedResponse(context, "Authentication failed");
            }
        }

        private bool IsPublicEndpoint(string path)
        {
            return _publicEndpoints.Any(endpoint => 
                path.StartsWith(endpoint, StringComparison.OrdinalIgnoreCase));
        }

        private static string? ExtractToken(HttpRequest request)
        {
            // Check Authorization header
            var authHeader = request.Headers.Authorization.FirstOrDefault();
            if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return authHeader["Bearer ".Length..].Trim();
            }

            // Check query parameter as fallback
            if (request.Query.TryGetValue("token", out var tokenValue))
            {
                return tokenValue.FirstOrDefault();
            }

            return null;
        }

        private async Task<ClaimsPrincipal?> ValidateTokenAsync(string token)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                
                // For demo purposes, we'll use a simple validation
                // In production, you would validate against your identity provider
                var validationParameters = GetTokenValidationParameters();
                
                var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);
                
                // Additional custom validation can be added here
                if (validatedToken is JwtSecurityToken jwtToken)
                {
                    // Validate token type
                    if (!jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
                    {
                        throw new SecurityTokenException("Invalid token algorithm");
                    }
                }

                return principal;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Token validation failed");
                return null;
            }
        }

        private TokenValidationParameters GetTokenValidationParameters()
        {
            // Get secret key from configuration
            var secretKey = _configuration["Authentication:SecretKey"] ?? "TechHive-Solutions-Default-Secret-Key-For-Development-Only-2024";
            var key = Encoding.UTF8.GetBytes(secretKey);

            return new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = _configuration["Authentication:Issuer"] ?? "TechHive.UserManagementAPI",
                ValidAudience = _configuration["Authentication:Audience"] ?? "TechHive.UserManagementAPI.Users",
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ClockSkew = TimeSpan.FromMinutes(5) // Allow 5 minutes clock skew
            };
        }

        private static async Task WriteUnauthorizedResponse(HttpContext context, string message)
        {
            context.Response.StatusCode = 401;
            context.Response.ContentType = "application/json";

            var response = new
            {
                statusCode = 401,
                error = "Unauthorized",
                message = message,
                details = "Please provide a valid authentication token in the Authorization header",
                timestamp = DateTime.UtcNow,
                path = context.Request.Path.Value
            };

            var jsonResponse = System.Text.Json.JsonSerializer.Serialize(response, new System.Text.Json.JsonSerializerOptions
            {
                PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
                WriteIndented = true
            });

            await context.Response.WriteAsync(jsonResponse);
        }
    }

    // Helper service for generating tokens (for testing purposes)
    public class TokenService
    {
        private readonly IConfiguration _configuration;

        public TokenService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(string userId, string email, string role = "User")
        {
            var secretKey = _configuration["Authentication:SecretKey"] ?? "TechHive-Solutions-Default-Secret-Key-For-Development-Only-2024";
            var key = Encoding.UTF8.GetBytes(secretKey);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim("sub", userId),
                    new Claim("userId", userId),
                    new Claim("email", email),
                    new Claim("role", role),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                    new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
                }),
                Expires = DateTime.UtcNow.AddHours(8), // 8 hour expiration
                Issuer = _configuration["Authentication:Issuer"] ?? "TechHive.UserManagementAPI",
                Audience = _configuration["Authentication:Audience"] ?? "TechHive.UserManagementAPI.Users",
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256)
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}
