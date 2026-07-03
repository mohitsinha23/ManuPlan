namespace ManuPlan.Maintenance.Models;

public class MttrMtbfDto
{
    public Guid WorkCenterID { get; set; }
    public double MttrMinutes { get; set; }
    public double MtbfMinutes { get; set; }
    public int TotalBreakdowns { get; set; }
    public int TotalMaintenanceWOs { get; set; }
}
