using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ManuPlan.WorkExecution.Enums;

namespace ManuPlan.WorkExecution.Models
{
    public class ProductionLog
    {
        [Key]
        public Guid LogID { get; set; } = Guid.NewGuid();

        [Required]
        public Guid WOID { get; set; }

        [Required]
        public Guid OpID { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        [Required]
        public EventType EventType { get; set; }

        public string DetailsJSON { get; set; }

        [Required]
        public Guid PerformedByFK { get; set; }

        [ForeignKey("WOID")]
        public WorkOrder WorkOrder { get; set; }

        [ForeignKey("OpID")]
        public WorkOperation Operation { get; set; }
    }
}
