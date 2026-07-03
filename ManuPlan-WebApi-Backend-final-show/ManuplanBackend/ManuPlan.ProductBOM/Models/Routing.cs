using ManuPlan.ProductBOM.Enums;

namespace ManuPlan.ProductBOM.Models
{
    public class Routing
    {
        public Guid RoutingID { get; set; }
        public Guid ProductID { get; set; }
        public Product Product { get; set; }

        public string Version { get; set; }
        public string OperationsJSON { get; set; }
        public RoutingStatus Status { get; set; }
        public bool IsDeleted { get; set; } = false;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
