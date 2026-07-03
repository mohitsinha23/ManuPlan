namespace ManuPlan.ProductBOM.DTOs
{
    public class ProductDropdownDto
    {
        public Guid ProductID { get; set; }
        public string Title { get; set; }  // Product Name
        public string SKU { get; set; }
        public string? Supplier { get; set; }  // Optional supplier info
        public string ProductType { get; set; }
    }
}
