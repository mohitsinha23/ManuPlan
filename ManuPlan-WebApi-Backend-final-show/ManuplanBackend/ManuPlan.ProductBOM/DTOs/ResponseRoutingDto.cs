using ManuPlan.ProductBOM.Enums;
using ManuPlan.ProductBOM.Models;

namespace ManuPlan.ProductBOM.DTOs
{
    public class RoutingResponseDto
    {
        public Guid RoutingID { get; set; }
        public Guid ProductID { get; set; }
        public string ProductTitle { get; set; }
        public string ProductSKU { get; set; }
        public string Version { get; set; }
        public List<RoutingOperation> Operations { get; set; }
        public RoutingStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}