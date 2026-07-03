using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ManuPlan.IAM.Enums;

namespace ManuPlan.IAM.Models
{
    public class AuditLog
    {
        [Key]
        public Guid AuditId { get; set; } = Guid.NewGuid();
        public Guid? UserId { get; set; }
        public User? User { get; set; }
        public AuditActions Action { get; set; }
        public ResourceType ResourceType { get; set; }
        public string ResourceID { get; set; } 
        public string DetailsJson { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
