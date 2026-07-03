namespace ManuPlan.Inventory.Models;

public class StockAlertDto
{
    public Guid AlertID { get; set; }
    public Guid ProductID { get; set; }
    public int LocationID { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string LotBatch { get; set; } = string.Empty;
    public string AlertType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal RequiredQuantity { get; set; }
    public decimal CurrentStock { get; set; }
    public decimal StillNeeded { get; set; }
    public string SourceReference { get; set; } = string.Empty;
    public Guid? POLineID { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
}

public class CreateStockAlertDto
{
    public Guid ProductID { get; set; }
    public int LocationID { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public string AlertType { get; set; } = string.Empty;
    public decimal RequiredQuantity { get; set; }
    public decimal CurrentStock { get; set; }
    public string SourceReference { get; set; } = string.Empty;
    public Guid? POLineID { get; set; }
}

public class UpdateStockAlertDto
{
    public decimal CurrentStock { get; set; }
    public string Status { get; set; } = string.Empty;
}
