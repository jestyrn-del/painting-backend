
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

    [HttpGet("new-count")]
    public async Task<IActionResult> NewCount(CancellationToken ct)
    {
        var count = await _dbContext.Requests
            .CountAsync(x => x.ArchivedAt == null && x.Status == "New", ct);
        return Ok(new { count });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] bool archived,
        CancellationToken cancellationToken
    )
    {
        var requests = await _dbContext.Requests
            .AsNoTracking()
            .Where(x => (x.ArchivedAt != null) == archived)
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
                x.ArchivedAt,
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
                x.ReplyHtml,
                x.NotifiedAt,
                x.NotifyAfter,
                x.PrivacyConsent,
                x.AdvertisingConsent,
                x.ArchivedAt,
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

    public record ChangeStatus([Required] string Status, [Required] string Previous);

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> SetStatus(Guid id, ChangeStatus change, CancellationToken ct)
    {
        if (change.Status is not ("New" or "InProgress" or "Completed" or "Cancelled"))
            return BadRequest();
        var count = await _dbContext.Requests
            .Where(x => x.Id == id && x.ArchivedAt == null && x.Status == change.Previous &&
                x.Reply == null && x.Status != "Sending")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, change.Status)
                .SetProperty(x => x.ArchivedAt, (change.Status == "Completed" || change.Status == "Cancelled") ? DateTime.UtcNow : (DateTime?)null)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), ct);
        return count == 1 ? NoContent() : Conflict(new { message = "Заявка изменилась. Обновите страницу." });
    }

    [HttpPut("{id:guid}/archive")]
    public async Task<IActionResult> Archive(Guid id, [FromBody] bool archived, CancellationToken ct)
    {
        var count = await _dbContext.Requests.Where(x => x.Id == id && x.Status != "Sending" &&
            (x.ArchivedAt == null) == archived && (archived || x.Reply == null))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, archived ? "Cancelled" : "InProgress")
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow)
                .SetProperty(x => x.ArchivedAt, archived ? DateTime.UtcNow : (DateTime?)null), ct);
        return count == 1 ? NoContent() : Conflict(new { message = "Не удалось изменить архив. Обновите страницу." });
    }

    public record Answer([Required, MaxLength(5000)] string Text, [MaxLength(60000)] string? Html = null);

    [HttpPost("{id:guid}/reply")]
    public async Task<IActionResult> Reply(Guid id, Answer answer, [FromServices] RequestMail mail,
        [FromServices] ILogger<RequestsAdminController> log, CancellationToken ct)
    {
        var query = _dbContext.Requests.Where(x => x.Id == id);
        var item = await query.AsNoTracking().SingleOrDefaultAsync(ct);
        if (item == null) return NotFound();
        string? html;
        try { html = ReplyMarkup.Clean(answer.Html); }
        catch (System.Xml.XmlException) { return BadRequest(new { message = "Проверьте форматирование и ссылки." }); }
        var email = item.Email;
        var text = answer.Text.Trim();
        var status = string.IsNullOrWhiteSpace(email) ? "Called" : "Sending";
        var changed = await query.Where(x => x.ArchivedAt == null && x.Reply == null && x.Status == item.Status &&
            (x.Status == "New" || x.Status == "InProgress")).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.Status, status)
            .SetProperty(x => x.ArchivedAt, status == "Called" ? DateTime.UtcNow : (DateTime?)null)
            .SetProperty(x => x.Reply, text)
            .SetProperty(x => x.ReplyHtml, html)
            .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), ct);
        if (changed == 0) return Conflict(new { message = "Заявка уже обработана. Обновите страницу." });

        if (!string.IsNullOrWhiteSpace(email))
        {
            try
            {
                await mail.SendAsync(email, $"Ответ на заявку № {id}", html ?? text, CancellationToken.None, html != null);
            }
            catch (Exception ex)
            {
                log.LogError(ex, "SMTP error for {RequestId}", id);
                await query.ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, item.Status)
                    .SetProperty(x => x.ReplyHtml, (string?)null)
                    .SetProperty(x => x.Reply, (string?)null));
                return StatusCode(502, new { message = "Отправка не подтверждена. Проверьте почту перед повтором." });
            }
            await query.ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "Answered")
                .SetProperty(x => x.ArchivedAt, DateTime.UtcNow)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow));
        }
        return NoContent();
    }
}
