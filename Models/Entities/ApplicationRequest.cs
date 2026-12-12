
namespace Engineering_backend.Models.Entities;

public static class RequestFormTypes
{
    public const string Calculation = "calculation";
    public const string ProductionVisit = "production_visit";
    public const string Callback = "callback";
}

public class ApplicationRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Тип формы: calculation, production_visit, callback
    public string FormType { get; set; } = null!;

    // Контактные данные
    public string Name { get; set; } = null!;
    public string Phone { get; set; } = null!;
    public string? Email { get; set; }

    // Общий комментарий
    public string? Comment { get; set; }

    // Согласия
    public bool PrivacyConsent { get; set; }
    public bool AdvertisingConsent { get; set; }

    // Статус заявки
    public string Status { get; set; } = "New";
    public string? Reply { get; set; }
    public string? ReplyHtml { get; set; }
    public DateTime? ArchivedAt { get; set; }
    public DateTime? NotifyAfter { get; set; }
    public DateTime? NotifiedAt { get; set; }

    // Даты
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Дополнительные данные форм
    public CalculationRequest? CalculationDetails { get; set; }
    public ProductionVisitRequest? ProductionVisitDetails { get; set; }

    // Файлы заявки
    public ICollection<RequestFile> RequestFiles { get; set; }
        = new List<RequestFile>();
}
