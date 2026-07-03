using System.Text.Json.Serialization;

namespace ManuPlan.CSFR.DTOs
{
    // Mirrors the ApiResponse<T> envelope used by IAMM and ProductBOM controllers.
    public class ApiResponse<T>
    {
        [JsonPropertyName("success")] public bool Success { get; set; }
        [JsonPropertyName("message")] public string? Message { get; set; }
        [JsonPropertyName("data")] public T? Data { get; set; }
    }

    // Only the fields CSFR cares about for validation/enrichment.
    public class ExternalUserDto
    {
        public Guid UserID { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? Role { get; set; }
        public string? Status { get; set; }
    }

    public class ExternalProductDto
    {
        public Guid ProductID { get; set; }
        public string? SKU { get; set; }
        public string? Name { get; set; }
        public string? Title { get; set; }
    }

    public class ExternalWorkOrderDto
    {
        public Guid WOID { get; set; }
        public Guid ProductID { get; set; }
        public string? Status { get; set; }
        public decimal? PlannedQty { get; set; }
        public decimal? CompletedQty { get; set; }
    }
}