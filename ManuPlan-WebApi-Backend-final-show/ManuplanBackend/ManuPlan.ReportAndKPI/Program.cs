
using System.Text;
using System.Text.Json;
using ManuPlan.ReportAndKPI.Data;
using ManuPlan.ReportAndKPI.Helpers;
using ManuPlan.ReportAndKPI.Repositories;
using ManuPlan.ReportAndKPI.Services;
using ManuPlan.ReportAndKPI.Services.Clients;          // ← ADD
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// --- Database ---
builder.Services.AddDbContext<ManuPlanDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// --- Repositories ---
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IKPIRepository, KPIRepository>();
builder.Services.AddScoped<IAuditPackageRepository, AuditPackageRepository>();

// --- Services ---
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IKPIService, KPIService>();
builder.Services.AddScoped<IAuditPackageService, AuditPackageService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IReportAggregationService, ReportAggregationService>();

// ─── ADD: Inter-service HTTP clients via Gateway ────────────────────
builder.Services.AddHttpContextAccessor();

var gatewayBase = builder.Configuration["GatewaySettings:BaseUrl"]
    ?? throw new InvalidOperationException("GatewaySettings:BaseUrl is not configured.");

builder.Services.AddHttpClient<IUserClient, UserClient>(c =>
    c.BaseAddress = new Uri(gatewayBase));

// ─── Metric clients used by ReportAggregationService ─────────────────
builder.Services.AddHttpClient<IWorkExecutionClient, WorkExecutionClient>(c =>
    c.BaseAddress = new Uri(gatewayBase));
builder.Services.AddHttpClient<IQualityMetricsClient, QualityMetricsClient>(c =>
    c.BaseAddress = new Uri(gatewayBase));
builder.Services.AddHttpClient<IInventoryMetricsClient, InventoryMetricsClient>(c =>
    c.BaseAddress = new Uri(gatewayBase));
builder.Services.AddHttpClient<ICostingMetricsClient, CostingMetricsClient>(c =>
    c.BaseAddress = new Uri(gatewayBase));

builder.Services.AddHttpClient("IamAudit");
builder.Services.AddScoped<IAuditService, AuditService>();
// ────────────────────────────────────────────────────────────────────

// ─── JWT Authentication ──────────────────────────────────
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
builder.Services.AddAuthorization();
// ─────────────────────────────────────────────────────────────

// --- API Infrastructure ---
builder.Services.AddProblemDetails();
builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter());

        o.JsonSerializerOptions.Converters.Add(new UtcDateTimeConverter());
        o.JsonSerializerOptions.Converters.Add(new UtcNullableDateTimeConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "ManuPlan - Module 4.10: Reporting, KPIs & Audit Packages API",
        Version = "v1"
    });

    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter: Bearer {token}"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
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
});

var app = builder.Build();

// EnsureCreated: creates tables if they don't exist, skips if they do (safe for existing DBs)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ManuPlanDbContext>();
    db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();