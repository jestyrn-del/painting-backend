using Engineering_backend.Data;
using Engineering_backend.Models.DTOs.Requests;
using Engineering_backend.Models.Entities;
using Engineering_backend.Services.Storage;
using Engineering_backend.Services.Email;
using Microsoft.EntityFrameworkCore;

namespace Engineering_backend.Services.Requests;

public class RequestService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly FileStorageService _fileStorageService;
    private readonly ILogger<RequestService> _logger;

    private readonly DevelopmentEmailService _emailService;

    public RequestService(
        ApplicationDbContext dbContext,
        FileStorageService fileStorageService,
        DevelopmentEmailService emailService,
        ILogger<RequestService> logger
    )
    {
        _dbContext = dbContext;
        _fileStorageService = fileStorageService;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<Guid> CreateCalculationRequestAsync(CreateCalculationRequestDto dto, CancellationToken cancellationToken = default)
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


    private const long MaxFileSize = 20 * 1024 * 1024; // 20 MB

    private static readonly HashSet<string> AllowedExtensions =
    [
        ".dwg",
    ".pdf",
    ".jpg",
    ".jpeg",
    ".png"
    ];

    private static void ValidateFiles(List<IFormFile>? files)
    {
        if (files is null)
            return;

        foreach (var file in files)
        {
            if (file.Length == 0)
                throw new ArgumentException(
                    $"Файл {file.FileName} пуст."
                );

            if (file.Length > MaxFileSize)
                throw new ArgumentException(
                    $"Файл {file.FileName} превышает допустимый размер 20 МБ."
                );

            var extension = Path.GetExtension(file.FileName);

            if (!AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException(
                    $"Формат файла {file.FileName} не поддерживается."
                );
        }
    }


    private async Task<Guid> SaveRequestAsync(
        ApplicationRequest request,
        List<IFormFile>? files,
        CancellationToken cancellationToken
    )
    {
        var uploadedKeys = new List<string>();

        ValidateFiles(files);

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

            await NotifyAboutNewRequestAsync(request, cancellationToken);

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

    private async Task NotifyAboutNewRequestAsync(
    ApplicationRequest request,
    CancellationToken cancellationToken
)
    {
        try
        {
            var settings = await _dbContext.EmailNotificationSettings
                .FirstOrDefaultAsync(x => x.Id == 1, cancellationToken);

            var recipient = settings?.RecipientEmail;

            if (string.IsNullOrWhiteSpace(recipient))
            {
                _logger.LogInformation(
                    "Email notification skipped: recipient is not configured."
                );

                return;
            }

            await _emailService.SendNewRequestNotificationAsync(
                recipient,
                request.Id,
                request.FormType,
                request.Name,
                request.Phone,
                request.Email,
                request.Comment,
                cancellationToken
            );
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to send notification for request {RequestId}.",
                request.Id
            );
        }
    }
}