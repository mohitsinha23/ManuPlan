using System.ComponentModel.DataAnnotations;

namespace ManuPlan.ProductBOM.Models
{
    public class BOMLine
    {
        [Required(ErrorMessage = "ComponentID is required!")]
        public Guid ComponentID { get; set; }

        [Required(ErrorMessage = "QtyPer is required!")]
        [Range(0.0001, double.MaxValue, ErrorMessage = "QtyPer must be greater than 0!")]
        public decimal QtyPer { get; set; }

        [Range(0, 1, ErrorMessage = "ScrapFactor must be between 0 and 1!")]
        public decimal ScrapFactor { get; set; } = 0;

        public string? ReferenceDesignator { get; set; }
    }
}