
namespace Engineering_backend.Models.Entities;

public class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Пользователь, которому принадлежит токен
    public Guid UserId { get; set; }

    public ApplicationUser User { get; set; } = null!;

    // SHA-256 хеш токена, не сам токен
    public string TokenHash { get; set; } = string.Empty;

    // Дата создания
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Срок действия
    public DateTime ExpiresAt { get; set; }

    // Дата отзыва (null — токен действителен)
    public DateTime? RevokedAt { get; set; }

    // Хеш нового токена при ротации
    public string? ReplacedByTokenHash { get; set; }

    public bool IsRevoked => RevokedAt.HasValue;

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;

    public bool IsActive => !IsRevoked && !IsExpired;
}
