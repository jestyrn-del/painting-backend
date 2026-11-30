namespace Engineering_backend.Models.Entities;

public class AdminLoginLink
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Администратор, которому предназначена ссылка.
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    // SuperAdmin, создавший приглашение.
    public Guid CreatedByUserId { get; set; }
    public ApplicationUser CreatedByUser { get; set; } = null!;

    // SHA-256 хеш одноразового токена.
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAt { get; set; }

    // Дата использования ссылки.
    public DateTime? UsedAt { get; set; }

    // Дата принудительного отзыва ссылки.
    public DateTime? RevokedAt { get; set; }

    public bool IsUsed => UsedAt.HasValue;

    public bool IsRevoked => RevokedAt.HasValue;

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;

    public bool IsActive =>
        !IsUsed && !IsRevoked && !IsExpired;
}