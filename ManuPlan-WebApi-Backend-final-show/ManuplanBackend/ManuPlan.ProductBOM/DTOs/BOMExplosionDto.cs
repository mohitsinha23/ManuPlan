namespace ManuPlan.ProductBOM.DTOs
{
    
    public class BOMExplosionResultDto
    {
        public Guid RootProductID { get; set; }
        public string RootProductSKU { get; set; } = string.Empty;
        public string RootProductTitle { get; set; } = string.Empty;
        public decimal RootQty { get; set; }
        public int MaxDepth { get; set; }

       
        public List<ExplodedRequirement> Components { get; set; } = new();

        
        public List<ExplodedRequirement> RawMaterials { get; set; } = new();


        public List<string> Warnings { get; set; } = new();
    }

    public class ExplodedRequirement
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
