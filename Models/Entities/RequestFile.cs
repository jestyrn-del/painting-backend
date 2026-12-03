
namespace Engineering_backend.Models.Entities;

public class RequestFile
{
    public Guid RequestId { get; set; }
    public Guid FileId { get; set; }

    public ApplicationRequest Request { get; set; } = null!;
    public StoredFile File { get; set; } = null!;
}
