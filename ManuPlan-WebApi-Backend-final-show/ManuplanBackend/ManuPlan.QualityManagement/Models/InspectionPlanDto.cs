using ManuPlan.QualityManagement.Enums;

namespace ManuPlan.QualityManagement.Models;

public class InspectionPlanDto
{
    public Guid PlanID { get; set; }
    public Guid ProductID { get; set; }
    public InspectionStage Stage { get; set; }
    public string SamplingRuleJSON { get; set; } = string.Empty;
    public string TestsJSON { get; set; } = string.Empty;
    public Guid CreatedByFK { get; set; }
    public InspectionPlanStatus Status { get; set; }
}
