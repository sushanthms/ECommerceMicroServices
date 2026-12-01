
using CatalogService.DTOs;
using CatalogService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CatalogService.Controllers
{
    [ApiController]// HTTP responses, model binding and validation
    [Route("api/[controller]")]// becomes /api/auth
    public class AuthController : ControllerBase// Provides methods like Ok(), BadRequest(), Unauthorized()
    {
        private readonly AuthService _authService;// Dependency Injection. The DI container provides the registered AuthService.

        public AuthController(AuthService authService)
        {
            _authService = authService;
        }

        // POST /api/auth/register
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            var result = await _authService.RegisterAsync(dto);

            if (result == null)
                return BadRequest(new { message = "Email is already registered." });

            return Ok(result);
        }

        // POST /api/auth/login
        [EnableRateLimiting("login")]
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            var result = await _authService.LoginAsync(dto);

            if (result == null)
                return Unauthorized(new { message = "Invalid email or password." });

            return Ok(result);
        }

        // POST /api/auth/google-login
        [HttpPost("google-login")]
        public async Task<IActionResult> GoogleLogin(GoogleLoginDto dto)
        {
            var result = await _authService.GoogleLoginAsync(dto.IdToken);

            if (result == null)
                return Unauthorized(new { message = "Google sign-in failed." });

            return Ok(result);
        }
    }
}
