using System.ComponentModel.DataAnnotations;

namespace ManuPlan.MPSAndMRP.DTOs
{
    public class MRPRunRequestDTO
    {
        [Required(ErrorMessage = "The Parameter field is Required.")]
        public string ParametersJSON { get; set; }
    }
}
