using Engineering_backend.Data;
using Engineering_backend.Models.DTOs.Requests;
using Engineering_backend.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Engineering_backend.Controllers;

[ApiController]
[Route("api/admin/email")]
[Authorize(Roles = "Admin,SuperAdmin")]
public class AdminEmailController : ControllerBase
{
    private readonly ApplicationDbContext _dbContext;

    public AdminEmailController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("recipient")]
    public async Task<IActionResult> GetRecipient(
        CancellationToken cancellationToken
    )
    {
        var settings = await _dbContext.EmailNotificationSettings
            .FirstOrDefaultAsync(cancellationToken);

        return Ok(new
        {
            email = settings?.RecipientEmail
        });
    }

    [HttpPut("recipient")]
    public async Task<IActionResult> SetRecipient(
        [FromBody] SetEmailRecipientDto dto,
        CancellationToken cancellationToken
    )
    {
        var settings = await _dbContext.EmailNotificationSettings
            .FirstOrDefaultAsync(cancellationToken);

        if (settings is null)
        {
            settings = new EmailNotificationSettings
            {
                Id = 1,
                RecipientEmail = dto.Email.Trim(),
                UpdatedAt = DateTime.UtcNow
            };

            _dbContext.EmailNotificationSettings.Add(settings);
        }
        else
        {
            settings.RecipientEmail = dto.Email.Trim();
            settings.UpdatedAt = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Адрес получателя сохранён.",
            email = settings.RecipientEmail
        });
    }

    [HttpDelete("recipient")]
    public async Task<IActionResult> DeleteRecipient(
        CancellationToken cancellationToken
    )
    {
        var settings = await _dbContext.EmailNotificationSettings
            .FirstOrDefaultAsync(cancellationToken);

        if (settings is not null)
        {
            settings.RecipientEmail = null;
            settings.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Ok(new
        {
            message = "Адрес получателя удалён."
        });
    }
}