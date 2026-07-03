using ManuPlan.ProductBOM.Enums;

namespace ManuPlan.ProductBOM.Models
{
    public class Product
    {
        public Guid ProductID { get; set; }
        public string SKU { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string UnitOfMeasure { get; set; }
        public ProductType ProductType { get; set; }
        public ProductStatus Status { get; set; }
        public bool IsDeleted { get; set; } = false;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}