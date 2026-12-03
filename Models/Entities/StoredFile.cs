
namespace Engineering_backend.Models.Entities;

public class StoredFile
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string FileName { get; set; } = null!;
    public string ContentType { get; set; } = null!;

    public long Size { get; set; }

    // Ключ объекта в S3
    public string StorageKey { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<RequestFile> RequestFiles { get; set; }
        = new List<RequestFile>();
}
