using Engineering_backend.Data;
using Engineering_backend.Models.DTOs.Requests;
using Engineering_backend.Models.Entities;
using Engineering_backend.Services.Storage;
using Microsoft.EntityFrameworkCore;

namespace Engineering_backend.Services.Requests;

public class RequestService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly FileStorageService _fileStorageService;
    private readonly ILogger<RequestService> _logger;

    public RequestService(
        ApplicationDbContext dbContext,
        FileStorageService fileStorageService,
        ILogger<RequestService> logger
    )
    {
        _dbContext = dbContext;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    public async Task<Guid> CreateCalculationRequestAsync(
        CreateCalculationRequestDto dto,
        CancellationToken cancellationToken = default
    )
    {
        var request = new ApplicationRequest
        {
            FormType = RequestFormTypes.Calculation,
            Name = dto.Name.Trim(),
            Phone = dto.Phone.Trim(),
            Email = dto.Email?.Trim(),
            Comment = dto.Comment?.Trim(),
            PrivacyConsent = dto.PrivacyConsent,
            AdvertisingConsent = dto.AdvertisingConsent,

            CalculationDetails = new CalculationRequest
            {
                Direction = dto.Direction.Trim(),
                EquipmentType = dto.EquipmentType?.Trim()
            }
        };

        return await SaveRequestAsync(
            request,
            dto.Files,
            cancellationToken
        );
    }

    public async Task<Guid> CreateProductionVisitRequestAsync(
        CreateProductionVisitRequestDto dto,
        CancellationToken cancellationToken = default
    )
    {
        var request = new ApplicationRequest
        {
            FormType = RequestFormTypes.ProductionVisit,
            Name = dto.Name.Trim(),
            Phone = dto.Phone.Trim(),
            PrivacyConsent = dto.PrivacyConsent,
            AdvertisingConsent = dto.AdvertisingConsent,

            ProductionVisitDetails = new ProductionVisitRequest
            {
                VisitDate = dto.VisitDate,
                VisitTime = dto.VisitTime
            }
        };

        return await SaveRequestAsync(
            request,
            null,
            cancellationToken
        );
    }

    public async Task<Guid> CreateCallbackRequestAsync(
        CreateCallbackRequestDto dto,
        CancellationToken cancellationToken = default
    )
    {
        var request = new ApplicationRequest
        {
            FormType = RequestFormTypes.Callback,
            Name = dto.Name.Trim(),
            Phone = dto.Phone.Trim(),
            PrivacyConsent = dto.PrivacyConsent,
            AdvertisingConsent = dto.AdvertisingConsent
        };

        return await SaveRequestAsync(
            request,
            null,
            cancellationToken
        );
    }

    private async Task<Guid> SaveRequestAsync(
        ApplicationRequest request,
        List<IFormFile>? files,
        CancellationToken cancellationToken
    )
    {
        var uploadedKeys = new List<string>();

        try
        {
            if (files is not null)
            {
                foreach (var file in files)
                {
                    if (file.Length == 0)
                        continue;

                    var storageKey = await _fileStorageService.UploadAsync(
                        file,
                        cancellationToken
                    );

                    uploadedKeys.Add(storageKey);

                    var storedFile = new StoredFile
                    {
                        FileName = Path.GetFileName(file.FileName),
                        ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                            ? "application/octet-stream"
                            : file.ContentType,
                        Size = file.Length,
                        StorageKey = storageKey
                    };

                    request.RequestFiles.Add(new RequestFile
                    {
                        Request = request,
                        File = storedFile
                    });
                }
            }

            _dbContext.Requests.Add(request);

            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Request {RequestId} of type {FormType} was created.",
                request.Id,
                request.FormType
            );

            return request.Id;
        }
        catch
        {
            foreach (var storageKey in uploadedKeys)
            {
                try
                {
                    await _fileStorageService.DeleteAsync(
                        storageKey,
                        cancellationToken
                    );
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "Failed to delete uploaded file {StorageKey} after request creation failed.",
                        storageKey
                    );
                }
            }

            throw;
        }
    }
}