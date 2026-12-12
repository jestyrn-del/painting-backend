
using Engineering_backend.Services.Email;
using Engineering_backend.Services.Storage;
using System.ComponentModel.DataAnnotations;
using Engineering_backend.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Engineering_backend.Controllers;

[ApiController]
[Route("api/requests")]
[Authorize(Roles = "Admin,SuperAdmin")]
public class RequestsAdminController : ControllerBase
{
    private readonly ApplicationDbContext _dbContext;

    public RequestsAdminController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        CancellationToken cancellationToken
    )
    {
        var requests = await _dbContext.Requests
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new
            {
                x.Id,
                x.FormType,
                x.Name,
                x.Phone,
                x.Email,
                x.Comment,
                Calculation = x.CalculationDetails == null ? null : new
                {
                    x.CalculationDetails.Direction,
                    x.CalculationDetails.EquipmentType
                },
                x.Status,
                x.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(requests);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var request = await _dbContext.Requests
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id,
                x.FormType,
                x.Name,
                x.Phone,
                x.Email,
                x.Comment,
                x.Reply,
                x.NotifiedAt,
                x.NotifyAfter,
                x.PrivacyConsent,
                x.AdvertisingConsent,
                x.Status,
                x.CreatedAt,
                x.UpdatedAt,

                Calculation = x.CalculationDetails == null
                    ? null
                    : new
                    {
                        x.CalculationDetails.Direction,
                        x.CalculationDetails.EquipmentType
                    },

                ProductionVisit = x.ProductionVisitDetails == null
                    ? null
                    : new
                    {
                        x.ProductionVisitDetails.VisitDate,
                        x.ProductionVisitDetails.VisitTime
                    },

                Files = x.RequestFiles.Select(rf => new
                {
                    rf.File.Id,
                    rf.File.FileName,
                    rf.File.ContentType,
                    rf.File.Size,
                    rf.File.CreatedAt
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (request is null)
            return NotFound(new { message = "Заявка не найдена." });

        return Ok(request);
    }

    [HttpGet("{id:guid}/files/{fileId:guid}")]
    public async Task<IActionResult> Download(Guid id, Guid fileId, [FromServices] FileStorageService storage, CancellationToken ct)
    {
        var file = await _dbContext.RequestFiles.Where(x => x.RequestId == id && x.FileId == fileId)
            .Select(x => x.File).SingleOrDefaultAsync(ct);
        if (file == null) return NotFound();
        return File(await storage.OpenAsync(file.StorageKey, ct), "application/octet-stream", file.FileName);
    }

    public record Answer([Required, MaxLength(5000)] string Text);

    [HttpPost("{id:guid}/reply")]
    public async Task<IActionResult> Reply(Guid id, Answer answer, [FromServices] RequestMail mail,
        [FromServices] ILogger<RequestsAdminController> log, CancellationToken ct)
    {
        var query = _dbContext.Requests.Where(x => x.Id == id);
        var item = await query.AsNoTracking().SingleOrDefaultAsync(ct);
        if (item == null) return NotFound();
        var email = item.Email;
        var text = answer.Text.Trim();
        var status = string.IsNullOrWhiteSpace(email) ? "Called" : "Sending";
        var changed = await query.Where(x => x.Status == "New").ExecuteUpdateAsync(s => s
            .SetProperty(x => x.Status, status)
            .SetProperty(x => x.Reply, text)
            .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), ct);
        if (changed == 0) return Conflict(new { message = "Заявка уже обработана. Обновите страницу." });

        if (!string.IsNullOrWhiteSpace(email))
        {
            try
            {
                await mail.SendAsync(email, $"Ответ на заявку № {id}", text, CancellationToken.None);
            }
            catch (Exception ex)
            {
                log.LogError(ex, "SMTP error for {RequestId}", id);
                await query.ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "New")
                    .SetProperty(x => x.Reply, (string?)null));
                return StatusCode(502, new { message = "Отправка не подтверждена. Проверьте почту перед повтором." });
            }
            await query.ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "Answered")
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow));
        }
        return NoContent();
    }
}
