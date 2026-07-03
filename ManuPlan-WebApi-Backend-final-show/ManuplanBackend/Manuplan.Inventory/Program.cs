// ============================================================
// Program.cs — Application Entry Point
// ============================================================
// This is the very first file that runs when the API starts.
// Think of it as the "setup checklist" — it:
//   1. Connects to the SQL Server database
//   2. Registers all Repositories and Services so ASP.NET can
//      inject them wherever they are needed (Dependency Injection)
//   3. Wires up controllers and Swagger (the browser-based API tester)
//   4. Adds the global error handler (ExceptionMiddleware) so any
//      unhandled crash returns a clean JSON error instead of a stack trace
// ============================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using ManuPlan.Inventory;
using ManuPlan.Inventory.Middleware;
using ManuPlan.Inventory.Repositories;
using ManuPlan.Inventory.Services;
using ManuPlan.Inventory.Services.Clients;

var builder = WebApplication.CreateBuilder(args);

// --- Database ---
// Tell EF Core to use SQL Server with the connection string from appsettings.json.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// --- Repositories (Data Access Layer) ---
// "Scoped" means one instance is created per HTTP request and disposed after it.
// Each interface is mapped to its concrete class so DI knows what to inject.
builder.Services.AddScoped<ILocationRepository, LocationRepository>();
builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();
builder.Services.AddScoped<IMaterialMovementRepository, MaterialMovementRepository>();
builder.Services.AddScoped<ICycleCountRepository, CycleCountRepository>();
builder.Services.AddScoped<ILotThresholdRepository, LotThresholdRepository>();
builder.Services.AddScoped<IStockAlertRepository, StockAlertRepository>();

// --- Services (Business Logic Layer) ---
// Same pattern as repositories — each service gets its repository injected automatically.
builder.Services.AddScoped<ILocationService, LocationService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IMaterialMovementService, MaterialMovementService>();
builder.Services.AddScoped<ICycleCountService, CycleCountService>();
builder.Services.AddScoped<ILotThresholdService, LotThresholdService>();
builder.Services.AddScoped<IStockAlertService, StockAlertService>();

// --- Inter-Service HTTP Clients ---

builder.Services.AddHttpClient("IamAudit");
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditService, AuditService>();

builder.Services.AddHttpClient<IQualityClientService, QualityClientService>(client =>
{
    client.BaseAddress = new Uri("http://localhost:5008");
    var key = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
        System.Text.Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:Key"]!));
    var serviceToken = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(
        new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(
            issuer: builder.Configuration["JwtSettings:Issuer"],
            audience: builder.Configuration["JwtSettings:Audience"],
            claims: new[] { new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, "Admin") },
            expires: DateTime.UtcNow.AddYears(1),
            signingCredentials: new Microsoft.IdentityModel.Tokens.SigningCredentials(key, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256)));
    client.DefaultRequestHeaders.Authorization =
        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", serviceToken);
});



// --- Authentication & Authorization ---
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidAudience = builder.Configuration["JwtSettings:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:Key"]!))
        };
    });

builder.Services.AddAuthorization();

// --- API Infrastructure ---
builder.Services.AddProblemDetails();
builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
// Swagger generates interactive API docs at /swagger in development.
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "ManuPlan - Module 7: Inventory & Lot Traceability API", Version = "v1" });
    
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter JWT token: Bearer {token}"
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
            new string[] {}
        }
    });
});

var app = builder.Build();

// Only show Swagger UI when running locally (not in production).
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers(); // Discover all [ApiController] classes automatically.

app.Run();
