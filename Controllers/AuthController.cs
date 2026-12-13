using Engineering_backend.Models.Admins;
using Engineering_backend.Models.Auth;
using Engineering_backend.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;


namespace Engineering_backend.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    public AuthController(AuthService authService)
    {
        _authService = authService;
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
    public IActionResult Me()
    {
        var user = HttpContext.Features.Get<CurrentAdmin>();
        if (user is null) return Unauthorized();

        return Ok(new
        {
            user_id = user.Id,
            mail = user.Email,
            username = user.UserName,
            displayName = user.Name,
            role = user.Roles,
            is_active = true,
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