namespace Engineering_backend.Services.Email;

public interface IEmailService
{
    Task SendAdminLoginLinkAsync(
        string email,
        string loginUrl,
        CancellationToken cancellationToken = default
    );
}