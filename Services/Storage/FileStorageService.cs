using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

namespace Engineering_backend.Services.Storage;

public class FileStorageService
{
    private readonly IAmazonS3 _s3Client;
    private readonly string _bucketName;

    public FileStorageService(IConfiguration configuration)
    {
        var serviceUrl = configuration["S3:ServiceUrl"]
            ?? throw new InvalidOperationException("S3:ServiceUrl is not configured.");

        _bucketName = configuration["S3:BucketName"]
            ?? throw new InvalidOperationException("S3:BucketName is not configured.");

        var accessKey = configuration["S3:AccessKey"]
            ?? throw new InvalidOperationException("S3:AccessKey is not configured.");

        var secretKey = configuration["S3:SecretKey"]
            ?? throw new InvalidOperationException("S3:SecretKey is not configured.");

        var useSsl = configuration.GetValue<bool>("S3:UseSSL");

        var s3Config = new AmazonS3Config
        {
            ServiceURL = serviceUrl,
            ForcePathStyle = true,
            UseHttp = !useSsl,
            AuthenticationRegion = "us-east-1"
        };

        _s3Client = new AmazonS3Client(
            new BasicAWSCredentials(accessKey, secretKey),
            s3Config
        );
    }

    public async Task<string> UploadAsync(
        IFormFile file,
        CancellationToken cancellationToken = default
    )
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("File is empty.", nameof(file));

        await EnsureBucketExistsAsync(cancellationToken);

        var extension = Path.GetExtension(file.FileName);
        var storageKey = $"{Guid.NewGuid():N}{extension}";

        await using var stream = file.OpenReadStream();

        var request = new PutObjectRequest
        {
            BucketName = _bucketName,
            Key = storageKey,
            InputStream = stream,
            ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                ? "application/octet-stream"
                : file.ContentType
        };

        await _s3Client.PutObjectAsync(request, cancellationToken);

        return storageKey;
    }

    public async Task DeleteAsync(
        string storageKey,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(storageKey))
            throw new ArgumentException("Storage key is required.", nameof(storageKey));

        await _s3Client.DeleteObjectAsync(
            _bucketName,
            storageKey,
            cancellationToken
        );
    }

    private async Task EnsureBucketExistsAsync(
        CancellationToken cancellationToken
    )
    {
        var response = await _s3Client.ListBucketsAsync(cancellationToken);

        var bucketExists = response.Buckets.Any(
            bucket => bucket.BucketName == _bucketName
        );

        if (!bucketExists)
        {
            await _s3Client.PutBucketAsync(
                new PutBucketRequest
                {
                    BucketName = _bucketName
                },
                cancellationToken
            );
        }
    }
}