using System.ComponentModel.DataAnnotations.Schema;

namespace ManuPlan.Inventory.Data;

[Table("LotThresholds")]
public class LotThreshold
{
    public int ThresholdID { get; set; }
    public Guid ProductID { get; set; }
    public int LocationID { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public decimal ThresholdQuantity { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Location Location { get; set; } = null!;
}
