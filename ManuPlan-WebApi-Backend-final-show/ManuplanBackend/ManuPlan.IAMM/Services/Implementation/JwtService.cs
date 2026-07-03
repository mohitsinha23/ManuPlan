using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using ManuPlan.IAM.Models;
using System.IdentityModel.Tokens.Jwt;
using ManuPlan.IAM.Services.Interface;

namespace ManuPlan.IAM.Services.Implementation
{
    public class JwtService : IJwtService
    {
        private readonly IConfiguration _configuration;
        public JwtService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(User user)
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_configuration["JwtSettings:Key"]));

            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Email,user.Email),
                new Claim(ClaimTypes.Role,user.Role.ToString())
            };

            var token = new JwtSecurityToken(
                    issuer: _configuration["JwtSettings:Issuer"],
                    audience: _configuration["JwtSettings:Audience"],
                    claims:claims,
                    expires:DateTime.UtcNow.AddMinutes(
                        double.Parse(_configuration["JwtSettings:ExpiryMinutes"])),
                    signingCredentials:credentials
                );

            return new JwtSecurityTokenHandler().WriteToken(token);
            
        }
    }
}
