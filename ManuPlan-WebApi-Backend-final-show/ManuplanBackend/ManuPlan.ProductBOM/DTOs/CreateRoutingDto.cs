using System.ComponentModel.DataAnnotations;
using ManuPlan.ProductBOM.Models;

namespace ManuPlan.ProductBOM.DTOs
{
    public class CreateRoutingDto
    {
        [Required(ErrorMessage = "ProductID is required!")]
        public Guid ProductID { get; set; }

        [Required(ErrorMessage = "Version is required!")]
        [MaxLength(20, ErrorMessage = "Version cannot exceed 20 characters!")]
        public string Version { get; set; }

        [Required(ErrorMessage = "Operations are required!")]
        [MinLength(1, ErrorMessage = "At least one operation is required!")]
        public List<RoutingOperation> Operations { get; set; }
    }
}