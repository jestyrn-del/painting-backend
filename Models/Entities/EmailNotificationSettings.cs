namespace Engineering_backend.Models.Entities;

public class EmailNotificationSettings
{
    // Используем фиксированный ID = 1,
    // чтобы в таблице существовала только одна настройка.
    public int Id { get; set; } = 1;

    public string? RecipientEmail { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}