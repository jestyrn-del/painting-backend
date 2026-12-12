using System.Net;
using System.Net.Mail;
using Engineering_backend.Data;
using Microsoft.EntityFrameworkCore;

namespace Engineering_backend.Services.Email;

public sealed class RequestMail(IConfiguration config)
{
    public async Task SendAsync(string recipient, string subject, string body, CancellationToken ct, bool html = false)
    {
        var smtp = config.GetSection("Smtp");
        using var client = new SmtpClient(smtp["Host"] ?? throw new InvalidOperationException("Set Smtp:Host"),
            smtp.GetValue("Port", 587)) { EnableSsl = smtp.GetValue("StartTls", true) };
        if (!string.IsNullOrEmpty(smtp["User"]))
            client.Credentials = new NetworkCredential(smtp["User"], smtp["Password"]);

        using var message = new MailMessage
        {
            From = new MailAddress(smtp["From"] ?? throw new InvalidOperationException("Set Smtp:From")),
            Subject = subject,
            IsBodyHtml = html,
            Body = body
        };
        message.To.Add(new MailAddress(recipient));
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        await client.SendMailAsync(message, timeout.Token);
    }
}

public sealed class NotificationWorker(IServiceScopeFactory scopes, ILogger<NotificationWorker> log)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var to = (await db.EmailNotificationSettings.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == 1, ct))?.RecipientEmail;
                if (!string.IsNullOrWhiteSpace(to))
                {
                    var due = db.Requests.Where(x => x.ArchivedAt == null && x.NotifyAfter <= DateTime.UtcNow);
                    var item = await due.AsNoTracking().OrderBy(x => x.NotifyAfter).FirstOrDefaultAsync(ct);
                    // Claim one item. Another worker can retry after a crash or SMTP failure.
                    if (item != null && await due.Where(x => x.Id == item.Id)
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.NotifyAfter, DateTime.UtcNow.AddMinutes(2)), ct) == 1)
                    {
                        var mail = scope.ServiceProvider.GetRequiredService<RequestMail>();
                        await mail.SendAsync(to, $"Новая заявка № {item.Id}",
                            $"Тип: {item.FormType}\nИмя: {item.Name}\nТелефон: {item.Phone}\nEmail: {item.Email}\n{item.Comment}", ct);
                        await db.Requests.Where(x => x.Id == item.Id).ExecuteUpdateAsync(s => s
                            .SetProperty(x => x.NotifyAfter, (DateTime?)null)
                            .SetProperty(x => x.NotifiedAt, DateTime.UtcNow), ct);
                        continue;
                    }
                }
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                log.LogError(ex, "Не удалось обработать очередь уведомлений");
            }
            await Task.Delay(5000, ct);
        }
    }
}
