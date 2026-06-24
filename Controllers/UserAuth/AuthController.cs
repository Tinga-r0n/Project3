using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Dapper;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;

namespace RaffleWebApi.Controllers.UserAuth
{
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public AuthController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [AllowAnonymous]
        [HttpPost("api/v1/auth/google")]
        public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.id_token))
            {
                return Unauthorized(new Response
                {
                    code = 401,
                    message = "Missing Google token",
                    data = null
                });
            }

            GoogleJsonWebSignature.Payload payload;
            try
            {
                payload = await GoogleJsonWebSignature.ValidateAsync(
                    request.id_token,
                    new GoogleJsonWebSignature.ValidationSettings
                    {
                        Audience = new[] { _configuration["GoogleAuth:ClientId"] }
                    });
            }
            catch
            {
                return Unauthorized(new Response
                {
                    code = 401,
                    message = "Invalid Google token",
                    data = null
                });
            }

            using var con = new MySqlConnection(Connection.Instance.RaffleConnection);
            con.Open();

            var user = con.QuerySingleOrDefault<dynamic>(
                @"SELECT user_id, email_address, status
                  FROM users
                  WHERE email_address = @Email
                  LIMIT 1;",
                new { Email = payload.Email });

            if (user == null)
            {
                return Unauthorized(new Response
                {
                    code = 401,
                    message = "Email is not allowed",
                    data = null
                });
            }

            if (!string.Equals((string)user.status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
            {
                return Unauthorized(new Response
                {
                    code = 401,
                    message = "User is inactive",
                    data = null
                });
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.user_id.ToString()),
                new Claim(ClaimTypes.Name, payload.Name ?? payload.Email),
                new Claim(ClaimTypes.Email, payload.Email),
                new Claim(ClaimTypes.Role, "ModuleUser")
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(8),
                signingCredentials: credentials);

            var jwt = new JwtSecurityTokenHandler().WriteToken(token);

            return Ok(new Response
            {
                code = 200,
                message = "Success",
                data = new
                {
                    token = jwt,
                    email = payload.Email,
                    name = payload.Name,
                    user_id = user.user_id
                }
            });
        }
    }
}