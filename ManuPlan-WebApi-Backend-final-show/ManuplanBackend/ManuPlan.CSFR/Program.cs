using System.Text;
using System.Text.Json.Serialization;
using ManuPlan.CSFR.Data;

using ManuPlan.CSFR.Repositories;
using ManuPlan.CSFR.Services;
using ManuPlan.CSFR.Services.Clients;          // ← ADD
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ManuPlanDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("CSFRDB")));

builder.Services.AddScoped<ICostCenterRepository, CostCenterRepository>();
builder.Services.AddScoped<IProductionCostRepository, ProductionCostRepository>();
builder.Services.AddScoped<IScrapRecordRepository, ScrapRecordRepository>();

builder.Services.AddScoped<ICostCenterService, CostCenterService>();
builder.Services.AddScoped<IProductionCostService, ProductionCostService>();
builder.Services.AddScoped<IScrapRecordService, ScrapRecordService>();
builder.Services.AddScoped<ICostingReportService, CostingReportService>();

// ─── ADD: Inter-service HTTP clients via Gateway ────────────────────
builder.Services.AddHttpContextAccessor();

var gatewayBase = builder.Configuration["GatewaySettings:BaseUrl"]
    ?? throw new InvalidOperationException("GatewaySettings:BaseUrl is not configured.");

builder.Services.AddHttpClient<IUserClient, UserClient>(c =>
    c.BaseAddress = new Uri(gatewayBase));
builder.Services.AddHttpClient<IProductClient, ProductClient>(c =>
    c.BaseAddress = new Uri(gatewayBase));
builder.Services.AddHttpClient<IWorkOrderClient, WorkOrderClient>(c =>
    c.BaseAddress = new Uri(gatewayBase));
builder.Services.AddHttpClient<IInventoryClient, InventoryClient>(c =>
    c.BaseAddress = new Uri(gatewayBase));

builder.Services.AddHttpClient("IamAudit");
builder.Services.AddScoped<IAuditService, AuditService>();
// ────────────────────────────────────────────────────────────────────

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

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "ManuPlan - Module 4.9: Costing, Scrap & Financial Reconciliation API",
        Version = "v1",
        Description = "Standard and actual costing, scrap accounting, variance analysis, and GL export."
    });

    // ─── ADD: Swagger mein Bearer token ka option ─────────────────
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
    // ─────────────────────────────────────────────────────────────
});

var app = builder.Build();

// Apply pending EF migrations on startup (creates CSFRDB tables if missing)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ManuPlan.CSFR.Data.ManuPlanDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();  // ← ADD (UseAuthorization se PEHLE)
app.UseAuthorization();
app.MapControllers();
app.Run();