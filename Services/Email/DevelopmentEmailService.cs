namespace Engineering_backend.Services.Email;

public class DevelopmentEmailService : IEmailService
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
}