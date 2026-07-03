using ManuPlan.ProductBOM.Enums;



namespace ManuPlan.ProductBOM.DTOs
{
    public class ProductResponseDto
    {
        public Guid ProductID { get; set; }
        public string SKU { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string UnitOfMeasure { get; set; }
        public ProductType ProductType { get; set; }
        public ProductStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}