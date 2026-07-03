using System.ComponentModel.DataAnnotations;
using ManuPlan.ProductBOM.Enums;

namespace ManuPlan.ProductBOM.DTOs
{
    public class CreateProductDto
    {
        [Required(ErrorMessage = "SKU is required!")]
        [MaxLength(50, ErrorMessage = "SKU cannot exceed 50 characters!")]
        public string SKU { get; set; }

        [Required(ErrorMessage = "Title is required!")]
        [MinLength(3, ErrorMessage = "Title must be at least 3 characters!")]
        [MaxLength(150, ErrorMessage = "Title cannot exceed 150 characters!")]
        public string Title { get; set; }

        [MaxLength(500, ErrorMessage = "Description cannot exceed 500 characters!")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Unit of measure is required!")]
        [MaxLength(20, ErrorMessage = "UOM cannot exceed 20 characters!")]
        public string UnitOfMeasure { get; set; }

        [Required(ErrorMessage = "Product type is required!")]
        public ProductType ProductType { get; set; }
    }
}