// Models/InterService/InterServiceNonConformanceDto.cs

namespace ManuPlan.Inventory.Models.InterService;

public class InterServiceNonConformanceDto
{
    public Guid RelatedWOID { get; set; }
    public DateTime DetectedAt { get; set; }
    public Guid DetectedByFK { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Severity { get; set; } = "Minor";
    public string? Disposition { get; set; }
    public string CAPAJSON { get; set; } = "{}";
    public string Status { get; set; } = "Open";
}
