using ManuPlan.IAM.Enums;
using System.ComponentModel.DataAnnotations;

namespace ManuPlan.IAM.DTOs
{
    public class CreateAuditLogDto
    {
        [Required(ErrorMessage = "UserID is required!")]
        public Guid UserId { get; set; }

        [Required(ErrorMessage = "Action is required!")]
        public AuditActions Action { get; set; }

        [Required(ErrorMessage = "ResourceType is required!")]
        public ResourceType ResourceType { get; set; }

        [Required(ErrorMessage = "ResourceID is required!")]
        public string ResourceID { get; set; }

        public string DetailsJSON { get; set; }
    }
}