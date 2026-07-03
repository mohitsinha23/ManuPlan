namespace ManuPlan.MPSAndMRP.DTOs.External
{
    public class BOMServiceResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<BOMResponseDto> Data { get; set; }
    }

    public class BOMResponseDto
    {
        public Guid BOMID { get; set; }
        public Guid ProductID { get; set; }
        public string Version { get; set; }
        public string Status { get; set; }
        public List<BOMLineItem> Lines { get; set; }
    }

    // BOM LinesJSON parse
    public class BOMLineItem
    {
        public Guid ComponentID { get; set; }

        public decimal QtyPer { get; set; }

        public decimal ScrapFactor { get; set; }

        public string ReferenceDesignator { get; set; }
    }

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
        public string ProductType { get; set; }
    }

    public class RoutingServiceResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<RoutingExternalDto> Data { get; set; }
    }

    public class RoutingExternalDto
    {
        public Guid RoutingID { get; set; }
        public Guid ProductID { get; set; }
        public string Version { get; set; }
        public string Status { get; set; }
    }
}