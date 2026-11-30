using System.Security.Cryptography;
using System.Text;
using Engineering_backend.Data;
using Engineering_backend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Engineering_backend.Services.Auth;

public class MagicLinkService
{
    private readonly ApplicationDbContext _dbContext;

    private static readonly TimeSpan LinkLifetime =
        TimeSpan.FromMinutes(15);

    public MagicLinkService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<string> CreateAsync(
        ApplicationUser user,
        Guid createdByUserId)
    {
        var now = DateTime.UtcNow;

        // Отзываем предыдущие неиспользованные ссылки.
        var previousLinks = await _dbContext.AdminLoginLinks
            .Where(link =>
                link.UserId == user.Id &&
                link.UsedAt == null &&
                link.RevokedAt == null &&
                link.ExpiresAt > now)
            .ToListAsync();

        foreach (var link in previousLinks)
        {
            link.RevokedAt = now;
        }

        // Генерируем криптографически случайный токен.
        var randomBytes = RandomNumberGenerator.GetBytes(32);

        var token = Convert.ToBase64String(randomBytes)
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');

        var tokenHash = HashToken(token);

        var loginLink = new AdminLoginLink
        {
            UserId = user.Id,
            CreatedByUserId = createdByUserId,
            TokenHash = tokenHash,
            CreatedAt = now,
            ExpiresAt = now.Add(LinkLifetime)
        };

        _dbContext.AdminLoginLinks.Add(loginLink);

        await _dbContext.SaveChangesAsync();

        // Возвращаем исходный токен только для отправки письма.
        return token;
    }

    public async Task<ApplicationUser?> ConsumeAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var now = DateTime.UtcNow;
        var tokenHash = HashToken(token);

        var loginLink = await _dbContext.AdminLoginLinks
            .AsNoTracking()
            .SingleOrDefaultAsync(link =>
                link.TokenHash == tokenHash);

        if (loginLink is null)
            return null;

        // Атомарно помечаем ссылку использованной.
        // Только один параллельный запрос сможет изменить запись.
        var updatedRows = await _dbContext.AdminLoginLinks
            .Where(link =>
                link.Id == loginLink.Id &&
                link.UsedAt == null &&
                link.RevokedAt == null &&
                link.ExpiresAt > now)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(link => link.UsedAt, now));

        if (updatedRows != 1)
            return null;

        var user = await _dbContext.Users
            .SingleOrDefaultAsync(user =>
                user.Id == loginLink.UserId &&
                user.IsActive);

        return user;
    }

    private static string HashToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);
        var hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash);
    }
}
