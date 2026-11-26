using CatalogService.DTOs;

namespace CatalogService.Services
{
    public interface IAuthService
    {
        Task<AuthResponseDto?> RegisterAsync(RegisterDto dto);
        Task<AuthResponseDto?> LoginAsync(LoginDto dto);
        Task<AuthResponseDto?> GoogleLoginAsync(string idToken);
    }
}