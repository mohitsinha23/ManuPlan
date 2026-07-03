// Models/InterService/InterServiceMaterialMovementDto.cs

namespace ManuPlan.QualityManagement.Models.InterService;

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

// Sent to Inventory's /api/v1/inventory/lot-hold endpoint.
// Semantic intent: place a specific lot on quality hold (not a generic movement).
public class InterServiceLotHoldDto
{
    public Guid ProductID { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public Guid PerformedByFK { get; set; }
    public Guid? ReferenceID { get; set; }     // NC or InspectionResult ID
    public string? Notes { get; set; }
}
