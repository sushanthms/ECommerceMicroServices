using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CatalogService.Data;
using CatalogService.DTOs;
using CatalogService.Models;
using Google.Apis.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace CatalogService.Services
{
    public class AuthService : IAuthService
    {
        private readonly CatalogDbContext _db;
        private readonly IConfiguration _config;
        private readonly ILogger<AuthService> _logger;

        public AuthService(CatalogDbContext db, IConfiguration config, ILogger<AuthService> logger)
        {
            _db = db;
            _config = config;
            _logger = logger;
        }

        public async Task<AuthResponseDto?> RegisterAsync(RegisterDto dto)
        {
            _logger.LogInformation("Registration attempt for {Email}", dto.Email);

            var existing = await _db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (existing != null)
            {
                _logger.LogWarning("Registration failed - email already exists: {Email}", dto.Email);
                return null;
            }

            var user = new User
            {
                FullName = dto.FullName,
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = "User"
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            return new AuthResponseDto
            {
                Token = GenerateToken(user),
                FullName = user.FullName,
                Role = user.Role
            };
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
        {
            _logger.LogInformation("Login attempt for {Email}", dto.Email);

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null)
            {
                _logger.LogWarning("Login failed - no user found for {Email}", dto.Email);
                return null;
            }

            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                _logger.LogWarning("Login failed - wrong password for {Email}", dto.Email);
                return null;
            }

            return new AuthResponseDto
            {
                Token = GenerateToken(user),
                FullName = user.FullName,
                Role = user.Role
            };
        }

        public async Task<AuthResponseDto?> GoogleLoginAsync(string idToken)
        {
            GoogleJsonWebSignature.Payload payload;

            try
            {
                payload = await GoogleJsonWebSignature.ValidateAsync(
                    idToken,
                    new GoogleJsonWebSignature.ValidationSettings
                    {
                        Audience = new[] { _config["Google:ClientId"]! }
                    });
            }
            catch (InvalidJwtException)// we use jwt here because google tokenid is also jwt. 
            {// We are catching an exception related to the JWT format used by Google's ID token.
                return null;
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == payload.Email);// payload email is after the verification

            if (user == null)// if the emailid is not existing in the database then we create an account for the user
            {
                user = new User
                {
                    FullName = payload.Name,
                    Email = payload.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString()),
                    Role = "User"
                };

                _db.Users.Add(user);
                await _db.SaveChangesAsync();
            }

            return new AuthResponseDto
            {
                Token = GenerateToken(user),
                FullName = user.FullName,
                Role = user.Role
            };
        }

        // This was JwtHelper. Claims must stay the same: other services read them.
        private string GenerateToken(User user)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiry = double.Parse(_config["Jwt:ExpiryMinutes"] ?? "60");

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expiry),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}