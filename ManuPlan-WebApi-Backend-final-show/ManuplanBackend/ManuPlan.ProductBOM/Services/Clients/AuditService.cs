using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using ManuPlan.ProductBOM.Helpers;
using Microsoft.IdentityModel.Tokens;

namespace ManuPlan.ProductBOM.Services.Clients
{
   
    public class AuditService : IAuditService
    {
        private readonly IHttpClientFactory   _httpFactory;
        private readonly IConfiguration       _config;
        private readonly IHttpContextAccessor _accessor;
        private readonly ILogger<AuditService> _logger;

        
        private readonly string _auditUrl;

        
        private const string UserIdClaim =
            ApiMessage.userIdClaim;

        
        public static class Actions
        {
            public const int Created = 0;
            public const int Updated = 1;
            public const int Deleted = 2;
        }

        
        public static class Resources
        {
            public const int Product = 4;
            public const int BOM     = 5;
            public const int Routing = 6;
        }

        public AuditService(
            IHttpClientFactory    httpFactory,
            IConfiguration        config,
            IHttpContextAccessor  accessor,
            ILogger<AuditService> logger)
        {
            _httpFactory = httpFactory;
            _config      = config;
            _accessor    = accessor;
            _logger      = logger;
            _auditUrl    = config["AuditService:Url"]
                           ?? ApiMessage.url;
        }

        
        public void Log(int action, int resourceType, string resourceId, object details)
        {
            var userId = GetUserId();
            if (userId == Guid.Empty) return;   

            var detailsJson = JsonSerializer.Serialize(details);

            
            _ = SendAsync(userId, action, resourceType, resourceId, detailsJson);
        }

        

        private Guid GetUserId()
        {
            try
            {
                var claim = _accessor.HttpContext?
                    .User.FindFirstValue(UserIdClaim);

                return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
            }
            catch
            {
                return Guid.Empty;
            }
        }

        private async Task SendAsync(
            Guid userId, int action, int resourceType, string resourceId, string detailsJson)
        {
            try
            {
                var serviceToken = BuildServiceJwt();

                var payload = new
                {
                    UserId       = userId,
                    Action       = action,
                    ResourceType = resourceType,
                    ResourceID   = resourceId,
                    DetailsJSON  = detailsJson
                };

                var json    = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var client = _httpFactory.CreateClient("IamAudit");
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", serviceToken);

                await client.PostAsync(_auditUrl, content);
            }
            catch (Exception ex)
            {
                
                _logger.LogWarning(ex,
                    "[AuditService] Failed to send audit log for resource {ResourceId}",
                    resourceId);
            }
        }

        private string BuildServiceJwt()
        {
            var key   = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(_config["JwtSettings:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer:             _config["JwtSettings:Issuer"],
                audience:           _config["JwtSettings:Audience"],
                claims:             new[] { new Claim(ClaimTypes.Role, "Admin") },
                expires:            DateTime.UtcNow.AddMinutes(5),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
