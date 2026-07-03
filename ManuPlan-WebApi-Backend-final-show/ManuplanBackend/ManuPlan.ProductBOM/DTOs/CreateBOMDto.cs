using System.ComponentModel.DataAnnotations;
using ManuPlan.ProductBOM.Models;

namespace ManuPlan.ProductBOM.DTOs
{
    public class CreateBOMDto
    {
        [Required(ErrorMessage = "ProductID is required!")]
        public Guid ProductID { get; set; }

        [Required(ErrorMessage = "Version is required!")]
        [MaxLength(20, ErrorMessage = "Version cannot exceed 20 characters!")]
        public string Version { get; set; }

        [Required(ErrorMessage = "BOM lines are required!")]
        [MinLength(1, ErrorMessage = "At least one BOM line is required!")]
        public List<BOMLine> Lines { get; set; }

        [Required(ErrorMessage = "Effective from date is required!")]
        public DateTime EffectiveFrom { get; set; }
    }
}