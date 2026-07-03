// Models/InterService/InterServiceMaintenanceWODto.cs

namespace ManuPlan.QualityManagement.Models.InterService;

public class InterServiceMaintenanceWODto
{
    public int? MaintID { get; set; }
    public Guid WorkCenterID { get; set; }
    public DateTimeOffset ReportedAt { get; set; }
    public int DowntimeMinutes { get; set; }
    public Guid PerformedByFK { get; set; }
    public string Status { get; set; } = "Reported";
    public string? Notes { get; set; }
}
