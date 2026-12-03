
namespace Engineering_backend.Models.Entities;

public class CalculationRequest
{
    public Guid RequestId { get; set; }

    public string? Direction { get; set; }
    public string? EquipmentType { get; set; }

    public ApplicationRequest Request { get; set; } = null!;
}
