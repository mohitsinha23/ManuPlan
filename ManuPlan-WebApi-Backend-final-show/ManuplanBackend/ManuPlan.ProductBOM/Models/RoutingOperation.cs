using System.ComponentModel.DataAnnotations;

namespace ManuPlan.ProductBOM.Models
{
    public class RoutingOperation
    {
        [Required(ErrorMessage = "OpSeq is required!")]
        [Range(1, int.MaxValue, ErrorMessage = "OpSeq must be greater than 0!")]
        public int OpSeq { get; set; }

        [Required(ErrorMessage = "WorkCenterID is required!")]
        public Guid WorkCenterID { get; set; }

        [Required(ErrorMessage = "StdTime is required!")]
        [Range(0, double.MaxValue, ErrorMessage = "StdTime cannot be negative!")]
        public decimal StdTime { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "SetupTime cannot be negative!")]
        public decimal SetupTime { get; set; } = 0;
    }
}