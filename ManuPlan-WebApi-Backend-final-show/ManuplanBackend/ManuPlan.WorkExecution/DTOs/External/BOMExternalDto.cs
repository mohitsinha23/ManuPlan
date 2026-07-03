namespace ManuPlan.WorkExecution.DTOs.External
{
    // Wrapper for the ProductBOM /api/boms/product/{productId} endpoint
    public class BOMServiceResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<BOMExternalDto> Data { get; set; } = new();
    }

    public class BOMExternalDto
    {
        public Guid BOMID { get; set; }
        public Guid ProductID { get; set; }
        public string Version { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public List<BOMLineExternalDto> Lines { get; set; } = new();
    }

    public class BOMLineExternalDto
    {
        public Guid ComponentID { get; set; }
        public decimal QtyPer { get; set; }
        public decimal ScrapFactor { get; set; }
        public string? ReferenceDesignator { get; set; }
    }
}
