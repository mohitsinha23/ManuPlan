// ============================================================
// Enums/MaterialMovementStatus.cs
// ============================================================
// The lifecycle state of a material movement record.
// We never delete movements — reversal keeps the audit trail intact.
// ============================================================

namespace ManuPlan.Inventory.Enums;

public enum MaterialMovementStatus
{
    Posted,   // The movement is active and counts towards inventory
    Reversed  // The movement was voided (cancelled). It still exists in DB for audit, but is ignored in calculations.
}
