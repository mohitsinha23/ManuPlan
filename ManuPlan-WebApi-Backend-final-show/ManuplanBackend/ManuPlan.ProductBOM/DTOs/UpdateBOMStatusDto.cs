using System.ComponentModel.DataAnnotations;
using ManuPlan.ProductBOM.Enums;

namespace ManuPlan.ProductBOM.DTOs
{
    public class UpdateBOMStatusDto
    {
        [Required(ErrorMessage = "Status is required!")]
        public BOMStatus Status { get; set; }
    }
}