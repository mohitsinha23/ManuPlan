using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ManuPlan.IAM.Enums
{
    public enum ResourceType
    {
        // IAM
        User,

        // Work Execution
        WorkOrder,
        WorkOperation,
        ProductionLog,

        // Product / BOM
        Product,
        BOM,
        Routing,

        // MPS & MRP
        MPS,
        MRPRun,
        PlannedOrder,

        // Inventory
        Inventory,
        Location,
        MaterialMovement,
        CycleCount,

        // Maintenance
        MaintenancePlan,
        MaintenanceWorkOrder,
        WorkCenter,
        ResourceAllocation,

        // Quality
        InspectionPlan,
        InspectionResult,
        NonConformance,

        // Cost / Finance
        CostCenter,
        ProductionCost,
        ScrapRecord,

        // Reports & KPI
        Report,
        KPI,

        // Audit
        AuditPackage
    }
}
