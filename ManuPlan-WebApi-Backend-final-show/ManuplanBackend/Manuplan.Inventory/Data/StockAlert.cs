using System.ComponentModel.DataAnnotations.Schema;

namespace ManuPlan.Inventory.Data;

[Table("StockAlerts")]
public class StockAlert
{
    public Guid AlertID { get; set; } = Guid.NewGuid();
    public Guid ProductID { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public int LocationID { get; set; }
    public decimal RequiredQuantity { get; set; }
    public decimal CurrentStock { get; set; }
    public decimal StillNeeded { get; set; }
    public string AlertType { get; set; } = string.Empty; // "Threshold" or "PORelease"
    public Guid? POLineID { get; set; }
    public string SourceReference { get; set; } = string.Empty;
    public string Status { get; set; } = "Active"; // "Active" or "Resolved"
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ResolvedAt { get; set; }

    public Location Location { get; set; } = null!;
}
