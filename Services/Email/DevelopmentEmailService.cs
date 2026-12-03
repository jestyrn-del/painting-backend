
namespace Engineering_backend.Services.Email;

public class DevelopmentEmailService
{
    private readonly ILogger<DevelopmentEmailService> _logger;

    public DevelopmentEmailService(
        ILogger<DevelopmentEmailService> logger)
    {
        _logger = logger;
    }

    public Task SendAdminLoginLinkAsync(
        string email,
        string loginUrl,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _logger.LogInformation(
            """
            ========================================
            DEVELOPMENT EMAIL
            To: {Email}
            Subject: Доступ администратора

            Для входа в административную панель
            перейдите по одноразовой ссылке:

            {LoginUrl}

            После входа вы можете установить
            собственный пароль в настройках профиля.
            ========================================
            """,
            email,
            loginUrl
        );

        return Task.CompletedTask;
    }

    public Task SendNewRequestNotificationAsync(
        string email,
        Guid requestId,
        string formType,
        string name,
        string phone,
        string? userEmail,
        string? comment,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _logger.LogInformation(
            """
            ========================================
            DEVELOPMENT EMAIL
            To: {Recipient}
            Subject: Новая заявка на сайте

            Новая заявка № {RequestId}

            Тип заявки: {FormType}
            Имя: {Name}
            Телефон: {Phone}
            Email: {UserEmail}
            Комментарий: {Comment}
            ========================================
            """,
            email,
            requestId,
            formType,
            name,
            phone,
            userEmail ?? "Не указан",
            comment ?? "Не указан"
        );

        return Task.CompletedTask;
    }
}
