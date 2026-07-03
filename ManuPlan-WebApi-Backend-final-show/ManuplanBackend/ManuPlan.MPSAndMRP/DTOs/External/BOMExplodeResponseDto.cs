namespace ManuPlan.MPSAndMRP.DTOs.External
{
    // Wrapper for the ProductBOM /api/boms/explode/{productId} endpoint response.
    public class BOMExplodeServiceResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public BOMExplosionResultExternal Data { get; set; } = new();
    }

    public class BOMExplosionResultExternal
    {
        public Guid RootProductID { get; set; }
        public string RootProductSKU { get; set; } = string.Empty;
        public string RootProductTitle { get; set; } = string.Empty;
        public decimal RootQty { get; set; }
        public int MaxDepth { get; set; }
        public List<ExplodedRequirementExternal> Components { get; set; } = new();
        public List<ExplodedRequirementExternal> RawMaterials { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }

    public class ExplodedRequirementExternal
    {
        public Guid ProductID { get; set; }
        public string ProductSKU { get; set; } = string.Empty;
        public string ProductTitle { get; set; } = string.Empty;
        public string ProductType { get; set; } = string.Empty;
        public string UnitOfMeasure { get; set; } = string.Empty;
        public decimal TotalQty { get; set; }
        public int DeepestLevel { get; set; }
    }
}
