using ManuPlan.IAM.Enums;

namespace ManuPlan.IAM.DTOs
{
    public class AuditLogResponseDto
    {
        public Guid AuditId { get; set; }
        public Guid? UserId { get; set; }
        public AuditActions Action { get; set; }
        public ResourceType ResourceType { get; set; }
        public string ResourceID { get; set; }
        public string DetailsJSON { get; set; }
        public DateTime Timestamp { get; set; }
    }
}