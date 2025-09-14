using UserManagementAPI.Middleware;
using UserManagementAPI.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Register services
builder.Services.AddSingleton<IUserService, UserService>();
builder.Services.AddSingleton<TokenService>();

// Add authentication configuration
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Authentication:SecretKey"] = "TechHive-Solutions-Secret-Key-For-JWT-Authentication-2024-Minimum-256-Bits",
    ["Authentication:Issuer"] = "TechHive.UserManagementAPI",
    ["Authentication:Audience"] = "TechHive.UserManagementAPI.Users"
});

// Add logging with enhanced configuration
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.SetMinimumLevel(LogLevel.Information);

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "User Management API - Enterprise Edition",
        Version = "v2.0",
        Description = "A comprehensive and secure API for managing user records in TechHive Solutions internal tools with enterprise-grade middleware pipeline including authentication, logging, and error handling",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "TechHive Solutions",
            Email = "support@techhive.com"
        }
    });
    
    // Add JWT authentication to Swagger
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token in the text input below.",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
    
    // Include XML comments for better API documentation
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
});

// Add CORS policy for development
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline in the correct order:
// 1. Exception handling middleware (FIRST - catches all unhandled exceptions)
app.UseMiddleware<ExceptionHandlingMiddleware>();

// 2. HTTPS redirection (before authentication)
app.UseHttpsRedirection();

// 3. CORS (before authentication)
app.UseCors("AllowAll");

// 4. Authentication middleware (SECOND - validates tokens)
app.UseMiddleware<TokenAuthenticationMiddleware>();

// 5. Swagger (after authentication for security)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "User Management API v2.0");
        c.RoutePrefix = string.Empty; // Set Swagger UI at the app's root
    });
}

// 6. Authorization (after authentication)
app.UseAuthorization();

// 7. Request logging middleware (LAST - logs all processed requests)
app.UseMiddleware<RequestLoggingMiddleware>();

// Map controllers
app.MapControllers();

// Add enhanced health check endpoint
app.MapGet("/health", () => Results.Ok(new { 
    Status = "Healthy", 
    Version = "2.0-Enterprise",
    Timestamp = DateTime.UtcNow,
    Features = new[] { 
        "Enhanced Validation", 
        "Exception Handling", 
        "Thread Safety", 
        "Email Duplication Check",
        "JWT Authentication",
        "Request/Response Logging",
        "Standardized Error Responses"
    },
    MiddlewarePipeline = new[] {
        "1. Exception Handling",
        "2. HTTPS Redirection", 
        "3. CORS",
        "4. Token Authentication",
        "5. Authorization",
        "6. Request Logging"
    }
}))
   .WithName("HealthCheck")
   .WithTags("Health")
   .AllowAnonymous();

// Add token generation endpoint for testing
app.MapPost("/auth/token", (TokenService tokenService, string userId, string email, string role = "User") =>
{
    var token = tokenService.GenerateToken(userId, email, role);
    return Results.Ok(new { 
        token = token,
        expiresIn = 28800, // 8 hours in seconds
        tokenType = "Bearer",
        userId = userId,
        email = email,
        role = role
    });
})
   .WithName("GenerateToken")
   .WithTags("Authentication")
   .AllowAnonymous();

app.Run();
