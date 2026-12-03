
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
}
