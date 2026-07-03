using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;  // ← ADD
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;                 // ← ADD
using ManuPlan.QualityManagement;
using ManuPlan.QualityManagement.Middleware;
using ManuPlan.QualityManagement.Repositories;
using ManuPlan.QualityManagement.Services;
using ManuPlan.QualityManagement.Services.Clients;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IInspectionPlanRepository, InspectionPlanRepository>();
builder.Services.AddScoped<IInspectionResultRepository, InspectionResultRepository>();
builder.Services.AddScoped<INonConformanceRepository, NonConformanceRepository>();

builder.Services.AddScoped<IInspectionPlanService, InspectionPlanService>();
builder.Services.AddScoped<IInspectionResultService, InspectionResultService>();
builder.Services.AddScoped<INonConformanceService, NonConformanceService>();

// --- Inter-Service HTTP Clients ---
builder.Services.AddHttpClient<IInventoryClientService, InventoryClientService>(client =>
{
    client.BaseAddress = new Uri("http://localhost:5005");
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
builder.Services.AddHttpClient<IMaintenanceClientService, MaintenanceClientService>(client =>
{
    client.BaseAddress = new Uri("http://localhost:5006");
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


builder.Services.AddHttpClient("IamAudit");
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditService, AuditService>();

// ─── ADD: JWT Authentication ──────────────────────────────────
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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
builder.Services.AddAuthorization();  // ← ADD
// ─────────────────────────────────────────────────────────────

builder.Services.AddProblemDetails();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "ManuPlan Quality Management API",
        Version = "v1",
        Description = "Module 6 — Quality Management & Inspection Plans"
    });

    // ─── ADD: Swagger Bearer token ────────────────────────────
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter: Bearer {token}"
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id   = "Bearer"
                }
            },
            new string[] {}
        }
    });
    // ─────────────────────────────────────────────────────────

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath);
});

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();  // ← ADD
app.UseAuthorization();
app.MapControllers();

app.Run();