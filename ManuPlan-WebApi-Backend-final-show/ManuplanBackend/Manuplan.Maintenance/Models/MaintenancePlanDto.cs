using ManuPlan.Maintenance.Enums;

namespace ManuPlan.Maintenance.Models;

public class MaintenancePlanDto
{
    public int MaintID { get; set; }
    public Guid WorkCenterID { get; set; }
    public int? FrequencyHours { get; set; }
    public int? FrequencyDays { get; set; }
    public string TaskListJSON { get; set; } = string.Empty;
    public DateTimeOffset NextDueAt { get; set; }
    public MaintenancePlanStatus Status { get; set; }
    public int ActiveWOCount { get; set; }
}
