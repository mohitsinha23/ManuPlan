// Models/InterService/InterServiceMaterialMovementDto.cs

namespace ManuPlan.Maintenance.Models.InterService;

public class InterServiceMaterialMovementDto
{
    public Guid ProductID { get; set; }
    public int? FromLocationID { get; set; }
    public int? ToLocationID { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public Guid PerformedByFK { get; set; }
    public DateTimeOffset? PerformedAt { get; set; }
    public string Reason { get; set; } = "Adjustment";
    public Guid? ReferenceID { get; set; }
}
