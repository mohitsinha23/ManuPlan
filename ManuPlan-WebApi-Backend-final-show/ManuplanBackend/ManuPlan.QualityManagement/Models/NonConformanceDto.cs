using ManuPlan.QualityManagement.Enums;

namespace ManuPlan.QualityManagement.Models;

public class NonConformanceDto
{
    public Guid NCID { get; set; }
    public Guid RelatedWOID { get; set; }
    public DateTime DetectedAt { get; set; }
    public Guid DetectedByFK { get; set; }
    public string Description { get; set; } = string.Empty;
    public NCSeverity Severity { get; set; }
    public NCDisposition? Disposition { get; set; }
    public string CAPAJSON { get; set; } = string.Empty;
    public NCStatus Status { get; set; }
}
