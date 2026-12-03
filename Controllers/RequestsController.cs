using Engineering_backend.Models.DTOs.Requests;
using Engineering_backend.Services.Requests;
using Microsoft.AspNetCore.Mvc;

namespace Engineering_backend.Controllers;

[ApiController]
[Route("api/requests")]
public class RequestsController : ControllerBase
{
    private readonly RequestService _requestService;

    public RequestsController(RequestService requestService)
    {
        _requestService = requestService;
    }

    [HttpPost("calculation")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateCalculation(
        [FromForm] CreateCalculationRequestDto dto,
        CancellationToken cancellationToken
    )
    {
        if (!dto.PrivacyConsent)
            return BadRequest(new
            {
                message = "Необходимо согласие на обработку персональных данных."
            });

        try
        {
            var requestId = await _requestService.CreateCalculationRequestAsync(
                dto,
                cancellationToken
            );

            return StatusCode(
                StatusCodes.Status201Created,
                new { id = requestId }
            );
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpPost("production-visit")]
    public async Task<IActionResult> CreateProductionVisit(
        [FromBody] CreateProductionVisitRequestDto dto,
        CancellationToken cancellationToken
    )
    {
        if (!dto.PrivacyConsent)
            return BadRequest(new
            {
                message = "Необходимо согласие на обработку персональных данных."
            });

        try
        {
            var requestId = await _requestService.CreateProductionVisitRequestAsync(
                dto,
                cancellationToken
            );

            return StatusCode(
                StatusCodes.Status201Created,
                new { id = requestId }
            );
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpPost("callback")]
    public async Task<IActionResult> CreateCallback(
        [FromBody] CreateCallbackRequestDto dto,
        CancellationToken cancellationToken
    )
    {
        if (!dto.PrivacyConsent)
            return BadRequest(new
            {
                message = "Необходимо согласие на обработку персональных данных."
            });

        try
        {
            var requestId = await _requestService.CreateCallbackRequestAsync(
                dto,
                cancellationToken
            );

            return StatusCode(
                StatusCodes.Status201Created,
                new { id = requestId }
            );
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }
}