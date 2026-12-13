using Engineering_backend.Models.Admins;
using Engineering_backend.Models.Auth;
using Engineering_backend.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Engineering_backend.Models.Entities;


namespace Engineering_backend.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly UserManager<ApplicationUser> _userManager;

    public AuthController(AuthService authService, UserManager<ApplicationUser> userManager)
    {
        _authService = authService;
        _userManager = userManager;
    }


    // POST /api/auth/login
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);

        if (result is null)
        {
            return Unauthorized(new
            {
                message = "Неверный email или пароль либо аккаунт недоступен."
            });
        }

        return Ok(result);
    }


    // POST /api/auth/magic-login
    [AllowAnonymous]
    [HttpPost("magic-login")]
    public async Task<IActionResult> MagicLogin(
    [FromBody] AdminMagicLoginRequest request)
    {
        var result = await _authService.MagicLoginAsync(request.Token);

        if (result is null)
        {
            return Unauthorized(new
            {
                message = "Ссылка недействительна, просрочена или уже использована."
            });
        }

        return Ok(result);
    }


    // GET /api/auth/me
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId) ||
            !Guid.TryParse(userId, out var parsedUserId))
        {
            return Unauthorized();
        }

        var user = await _userManager.FindByIdAsync(parsedUserId.ToString());

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(new
        {
            user_id = user.Id,
            mail = user.Email,
            username = user.UserName,
            displayName = user.GetDisplayName(),
            role = roles,
            is_active = user.IsActive,
            created_at = user.CreatedAt,
            last_login = user.LastLogin
        });
    }


    // POST /api/auth/refresh
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
    {
        var result = await _authService.RefreshAsync(request.RefreshToken);

        if (result is null)
        {
            return Unauthorized(new
            {
                message = "Refresh Token недействителен, просрочен или отозван."
            });
        }

        return Ok(result);
    }


    // POST /api/auth/logout
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest request)
    {
        await _authService.LogoutAsync(request.RefreshToken);

        return Ok(new
        {
            message = "Выход выполнен успешно."
        });
    }
}