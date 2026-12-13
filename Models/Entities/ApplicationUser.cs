using Microsoft.AspNetCore.Identity;

namespace Engineering_backend.Models.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    // Имя пользователя
    public override string? UserName { get; set; }

    [System.ComponentModel.DataAnnotations.MaxLength(100)]
    public string? DisplayName { get; set; }

    public string GetDisplayName() =>
        DisplayName ?? (UserName == Email ? Email?.Split('@')[0] : UserName) ?? string.Empty;

    // Активность аккаунта
    public bool IsActive { get; set; } = true;

    // Дата создания аккаунта
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Последняя авторизация
    public DateTime? LastLogin { get; set; }
}
