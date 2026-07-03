using System.ComponentModel.DataAnnotations;
using ManuPlan.ProductBOM.Enums;

namespace ManuPlan.ProductBOM.DTOs
{
    public class UpdateProductStatusDto
    {
        [Required(ErrorMessage = "Status is required!")]
        public ProductStatus Status { get; set; }
    }
}