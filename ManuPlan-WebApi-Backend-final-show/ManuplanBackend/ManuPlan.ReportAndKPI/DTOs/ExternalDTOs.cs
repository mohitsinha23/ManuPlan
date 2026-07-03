using System.Text.Json.Serialization;

namespace ManuPlan.ReportAndKPI.DTOs
{
    // Mirrors the ApiResponse<T> envelope used by IAMM (and ProductBOM) controllers.
    public class ApiResponse<T>
    {
        [JsonPropertyName("success")] public bool Success { get; set; }
        [JsonPropertyName("message")] public string? Message { get; set; }
        [JsonPropertyName("data")] public T? Data { get; set; }
    }

    // Only the fields ReportAndKPI cares about for validation/enrichment.
    // Property names match IAM's response (userId / name / email / role / status).
    public class ExternalUserDto
    {
        [JsonPropertyName("userId")] public Guid UserID { get; set; }
        [JsonPropertyName("name")]   public string? FullName { get; set; }
        [JsonPropertyName("email")]  public string? Email { get; set; }
        [JsonPropertyName("role")]   public string? Role { get; set; }
        [JsonPropertyName("status")] public string? Status { get; set; }
    }
}
