using ManuPlan.QualityManagement.Enums;

namespace ManuPlan.QualityManagement.Models;

public class InspectionResultDto
{
    public Guid ResultID { get; set; }
    public Guid PlanID { get; set; }
    public Guid WOID { get; set; }
    public string SampleID { get; set; } = string.Empty;
    public string TestResultsJSON { get; set; } = string.Empty;
    public Guid InspectorFK { get; set; }
    public DateTime InspectedAt { get; set; }
    public InspectionVerdict Verdict { get; set; }
    public string? EvidenceURI { get; set; }
    public InspectionResultStatus Status { get; set; }
}

// Called by WorkExecution when a WO is marked Completed.
// Auto-creates a Pending InspectionResult for the product's active InspectionPlan.
// Inspector then sees it on their dashboard and fills in the verdict.
public class WOTriggerDto
{
    public Guid WOID { get; set; }
    public Guid ProductID { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public decimal QuantityProduced { get; set; }
}

// Response payload for /wo-trigger
public class WOTriggerResultDto
{
    public Guid? ResultID { get; set; }              // Null if no plan found
    public Guid? PlanID { get; set; }
    public bool Triggered { get; set; }              // True if an inspection was created
    public string Message { get; set; } = string.Empty;
}
