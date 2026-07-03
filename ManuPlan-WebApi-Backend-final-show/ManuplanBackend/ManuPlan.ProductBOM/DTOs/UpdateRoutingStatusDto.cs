using System.ComponentModel.DataAnnotations;
using ManuPlan.ProductBOM.Enums;

namespace ManuPlan.ProductBOM.DTOs
{
    public class UpdateRoutingStatusDto
    {
        [Required(ErrorMessage = "Status is required!")]
        public RoutingStatus Status { get; set; }
    }
}