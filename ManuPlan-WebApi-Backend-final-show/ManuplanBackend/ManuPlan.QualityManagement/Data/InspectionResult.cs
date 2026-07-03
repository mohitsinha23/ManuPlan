using ManuPlan.QualityManagement.Enums;

namespace ManuPlan.QualityManagement.Data;

public class InspectionResult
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

    public InspectionPlan Plan { get; set; } = null!;
}
