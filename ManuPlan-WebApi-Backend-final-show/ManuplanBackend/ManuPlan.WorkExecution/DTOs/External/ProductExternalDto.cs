namespace ManuPlan.WorkExecution.DTOs.External
{
    public class ProductServiceResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public ProductExternalDto Data { get; set; }
    }

    public class ProductExternalDto
    {
        public Guid ProductID { get; set; }
        public string Title { get; set; }
        public string SKU { get; set; }
        public string Status { get; set; }
        public string ProductType { get; set; }    // Finished / Component / Raw
    }
}
