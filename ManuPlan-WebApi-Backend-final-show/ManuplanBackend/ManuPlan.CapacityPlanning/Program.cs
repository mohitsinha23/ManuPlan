using System.Text;                                      // ← ADD
using System.Text.Json.Serialization;
using ManuPlan.CapacityPlanning.Data;
using ManuPlan.CapacityPlanning.Helpers;
using ManuPlan.CapacityPlanning.Middleware;
using ManuPlan.CapacityPlanning.Repositories.Implementations;
using ManuPlan.CapacityPlanning.Repositories.Interfaces;
using ManuPlan.CapacityPlanning.Services.Clients;
using ManuPlan.CapacityPlanning.Services.Implementations;
using ManuPlan.CapacityPlanning.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;   // ← ADD
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;                  // ← ADD

namespace ManuPlan.CapacityPlanning
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddDbContext<CapacityDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("CapacityPlanning")));

            // Repositories
            builder.Services.AddScoped<IWorkCenterRepository, WorkCenterRepository>();
            builder.Services.AddScoped<IResourceAllocationRepository, ResourceAllocationRepository>();

            // Services
            builder.Services.AddScoped<IWorkCenterService, WorkCenterService>();
            builder.Services.AddScoped<IResourceAllocationService, ResourceAllocationService>();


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

            builder.Services.AddCors(options =>
                {
                    options.AddPolicy(
                        "AllowAllServices",
                        policy =>
                        {
                            policy.WithOrigins(
                                "http://localhost:5000",
                                "http://localhost:5001",
                                "http://localhost:5002",
                                "http://localhost:5003",
                                "http://localhost:5004",
                                "http://localhost:5005",
                                "http://localhost:5006",
                                "http://localhost:5007"
                            )
                            .AllowAnyHeader()
                            .AllowAnyMethod();
                        });
                });


            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());

                    options.JsonSerializerOptions.Converters.Add(new UtcDateTimeConverter());
                    options.JsonSerializerOptions.Converters.Add(new UtcNullableDateTimeConverter());
                });

            builder.Services.Configure<ApiBehaviorOptions>(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var errors = context.ModelState
                        .Where(x => x.Value.Errors.Count > 0
                                 && x.Key != "dto"
                                 && x.Key != "$")
                        .SelectMany(x => x.Value.Errors)
                        .Select(e =>
                        {
                            if (e.Exception != null ||
                                e.ErrorMessage.Contains("JSON value") ||
                                e.ErrorMessage.Contains("Path:") ||
                                e.ErrorMessage.Contains("LineNumber:"))
                                return "Invalid value provided for field. Please check your input.";
                            return e.ErrorMessage;
                        })
                        .Where(msg => !string.IsNullOrWhiteSpace(msg))
                        .Distinct()
                        .ToList();

                    if (!errors.Any()) errors = new List<string>
                    {
                        "Invalid request. Please check all fields and try again."
                    };

                    return new BadRequestObjectResult(new ErrorResponse
                    {
                        StatusCode = 400,
                        ErrorCode = "VALIDATION_ERROR",
                        Message = "One or more validation errors occurred.",
                        Errors = errors,
                        Timestamp = DateTime.UtcNow
                    });
                };
            });

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new() { Title = "ManuPlan Capacity Planning API", Version = "v1" });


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

            builder.Services.AddHttpClient();

            // Named HttpClient used by AuditMiddleware
            builder.Services.AddHttpClient("IamAudit");

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<IAuditService, AuditService>();
            builder.Services.AddScoped<IWorkExecutionClient, WorkExecutionClient>();

            var app = builder.Build();

            app.UseMiddleware<ExceptionMiddleware>();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            app.UseHttpsRedirection();

            app.UseCors("AllowAllServices");
            app.UseAuthentication();  // ← ADD
            app.UseAuthorization();
            app.MapControllers();
            app.Run();
        }
    }
}