// ============================================================
// Enums/MaterialMovementReason.cs
// ============================================================
// Why a material movement happened. This is important for
// reporting and traceability — you can filter all movements
// by reason to understand consumption, returns, etc.
// ============================================================

namespace ManuPlan.Inventory.Enums;

public enum MaterialMovementReason
{
    WOIssue,      // Material issued TO a Work Order (consumed in production)
    WOReturn,     // Unused material returned FROM a Work Order back to stock
    WOCompletion, // Goods produced FROM a Work Order (completed WO output stored)
    Transfer,     // Material moved from one location to another (no WO involved)
    Adjustment,   // Manual correction after a cycle count discrepancy
    GoodsReceipt, // New material received from a supplier (no "from" location)
    QualityHold   // Lot placed on hold due to failed quality inspection (NC raised)
}
