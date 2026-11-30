using Engineering_backend.Data;
using Engineering_backend.Models.Auth;
using Engineering_backend.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Engineering_backend.Services.Auth;

public class AuthService
{
    private readonly MagicLinkService _magicLinkService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly TokenService _tokenService;
    private readonly ApplicationDbContext _dbContext;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        TokenService tokenService,
        ApplicationDbContext dbContext,
        MagicLinkService magicLinkService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
        _dbContext = dbContext;
        _magicLinkService = magicLinkService;
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);

        if (user is null || !user.IsActive)
            return null;

        var passwordResult = await _signInManager
            .CheckPasswordSignInAsync(
                user,
                request.Password,
                lockoutOnFailure: true
            );

        if (!passwordResult.Succeeded)
            return null;

        var tokens = await _tokenService.GenerateTokensAsync(user);

        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokens.RefreshTokenHash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = tokens.RefreshTokenExpiresAt
        };

        user.LastLogin = DateTime.UtcNow;

        _dbContext.RefreshTokens.Add(refreshToken);

        await _dbContext.SaveChangesAsync();

        return new AuthResponse
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshToken,
            TokenType = "Bearer",
            AccessTokenExpiresAt = tokens.AccessTokenExpiresAt,
            RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt
        };
    }

    public async Task<AuthResponse?> MagicLoginAsync(string token)
    {
        // Проверяем и погашаем одноразовую ссылку.
        var user = await _magicLinkService.ConsumeAsync(token);

        if (user is null)
            return null;

        var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
        var isSuperAdmin = await _userManager.IsInRoleAsync(user, "SuperAdmin");

        if (!isAdmin && !isSuperAdmin)
            return null;

        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
        }

        // Генерируем новую пару JWT-токенов.
        var tokens = await _tokenService.GenerateTokensAsync(user);

        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokens.RefreshTokenHash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = tokens.RefreshTokenExpiresAt
        };

        user.LastLogin = DateTime.UtcNow;

        _dbContext.RefreshTokens.Add(refreshToken);

        await _dbContext.SaveChangesAsync();

        return new AuthResponse
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshToken,
            TokenType = "Bearer",
            AccessTokenExpiresAt = tokens.AccessTokenExpiresAt,
            RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt
        };
    }

    public async Task<AuthResponse?> RefreshAsync(string refreshTokenValue)
    {
        if (string.IsNullOrWhiteSpace(refreshTokenValue))
            return null;

        var now = DateTime.UtcNow;
        var tokenHash = TokenService.HashRefreshToken(refreshTokenValue);

        var storedToken = await _dbContext.RefreshTokens
            .Include(rt => rt.User)
            .SingleOrDefaultAsync(rt => rt.TokenHash == tokenHash);

        if (storedToken is null)
            return null;

        // Обнаружено повторное использование отозванного токена.
        // Отзываем все ещё активные Refresh Tokens этого пользователя.
        if (storedToken.IsRevoked)
        {
            var activeTokens = await _dbContext.RefreshTokens
                .Where(rt =>
                    rt.UserId == storedToken.UserId &&
                    rt.RevokedAt == null &&
                    rt.ExpiresAt > now)
                .ToListAsync();

            foreach (var token in activeTokens)
                token.RevokedAt = now;

            await _dbContext.SaveChangesAsync();

            return null;
        }

        // Просроченный токен или неактивный пользователь.
        if (storedToken.IsExpired || !storedToken.User.IsActive)
        {
            if (!storedToken.IsRevoked)
            {
                storedToken.RevokedAt = now;
                await _dbContext.SaveChangesAsync();
            }

            return null;
        }

        // Создаём новую пару токенов.
        var tokens = await _tokenService.GenerateTokensAsync(storedToken.User);

        // Отзываем старый Refresh Token и связываем его с новым.
        storedToken.RevokedAt = now;
        storedToken.ReplacedByTokenHash = tokens.RefreshTokenHash;

        // Сохраняем новый Refresh Token.
        var newRefreshToken = new RefreshToken
        {
            UserId = storedToken.UserId,
            TokenHash = tokens.RefreshTokenHash,
            CreatedAt = now,
            ExpiresAt = tokens.RefreshTokenExpiresAt
        };

        _dbContext.RefreshTokens.Add(newRefreshToken);

        await _dbContext.SaveChangesAsync();

        return new AuthResponse
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshToken,
            TokenType = "Bearer",
            AccessTokenExpiresAt = tokens.AccessTokenExpiresAt,
            RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt
        };
    }

    public async Task LogoutAsync(string refreshTokenValue)
    {
        if (string.IsNullOrWhiteSpace(refreshTokenValue))
            return;

        var tokenHash = TokenService.HashRefreshToken(refreshTokenValue);

        var storedToken = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(rt => rt.TokenHash == tokenHash);

        if (storedToken is null || storedToken.IsRevoked)
            return;

        storedToken.RevokedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
    }
}
