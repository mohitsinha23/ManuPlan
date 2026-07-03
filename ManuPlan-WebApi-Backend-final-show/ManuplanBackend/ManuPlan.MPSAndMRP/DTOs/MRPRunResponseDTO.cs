using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace ManuPlan.MPSAndMRP.DTOs
{
    public class MRPRunResponseDTO
    {
        public Guid RunID { get; set; }
        public DateTime RunDate { get; set; }
        public object ParametersJSON { get; set; }
        public object ResultsSummaryJSON { get; set; }
        public Guid GeneratedBy { get; set; }
        public DateTime GeneratedAt { get; set; }
        public string Status { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<PlannedOrderResponseDTO> PlannedOrders { get; set; }
    }
}
