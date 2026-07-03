namespace ManuPlan.ProductBOM.DTOs;

public class BOMLineEnrichedDto
{
    public Guid ComponentID { get; set; }
    public decimal QtyPer { get; set; }
    public decimal ScrapFactor { get; set; }
    public string? ReferenceDesignator { get; set; }
    public string ComponentType { get; set; } = "Raw";
}
