using ManuPlan.Maintenance.Enums;

namespace ManuPlan.Maintenance.Models;

public class UpdateMaintenanceWODto
{
    public int? MaintID { get; set; }
    public Guid WorkCenterID { get; set; }
    public DateTimeOffset ReportedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public int DowntimeMinutes { get; set; }
    public Guid PerformedByFK { get; set; }
    public MaintenanceWOStatus Status { get; set; }
    public string? Notes { get; set; }
}
