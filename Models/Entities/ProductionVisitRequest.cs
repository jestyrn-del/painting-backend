
namespace Engineering_backend.Models.Entities;

public class ProductionVisitRequest
{
    public Guid RequestId { get; set; }

    public DateOnly VisitDate { get; set; }

    // morning или afternoon
    public string VisitTime { get; set; } = "morning";

    public ApplicationRequest Request { get; set; } = null!;
}
