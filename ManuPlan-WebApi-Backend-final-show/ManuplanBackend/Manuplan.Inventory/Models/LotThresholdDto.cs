namespace ManuPlan.Inventory.Models;

public class LotThresholdDto
{
    public int ThresholdID { get; set; }
    public Guid ProductID { get; set; }
    public int LocationID { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string LotBatch { get; set; } = string.Empty;
    public decimal ThresholdQuantity { get; set; }
    public bool IsActive { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public class CreateLotThresholdDto
{
    public Guid ProductID { get; set; }
    public int LocationID { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public decimal ThresholdQuantity { get; set; }
    public Guid CreatedBy { get; set; }
}

public class UpdateLotThresholdDto
{
    public decimal ThresholdQuantity { get; set; }
    public bool IsActive { get; set; }
}
