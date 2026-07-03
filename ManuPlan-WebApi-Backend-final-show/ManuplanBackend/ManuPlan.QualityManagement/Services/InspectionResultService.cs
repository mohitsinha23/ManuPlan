// Services/InspectionResultService.cs

using ManuPlan.QualityManagement.Data;
using ManuPlan.QualityManagement.Enums;
using ManuPlan.QualityManagement.Models;
using ManuPlan.QualityManagement.Models.InterService;
using ManuPlan.QualityManagement.Repositories;
using ManuPlan.QualityManagement.Services.Clients;

namespace ManuPlan.QualityManagement.Services;

public class InspectionResultService : IInspectionResultService
{
    private readonly IInspectionResultRepository _repository;
    private readonly INonConformanceRepository _ncRepository;
    private readonly IInspectionPlanRepository _planRepository;
    private readonly IInventoryClientService _inventoryClient;
    private readonly ILogger<InspectionResultService> _logger;
    private readonly IAuditService _audit;

    public InspectionResultService(
        IInspectionResultRepository repository,
        INonConformanceRepository ncRepository,
        IInspectionPlanRepository planRepository,
        IInventoryClientService inventoryClient,
        ILogger<InspectionResultService> logger,
        IAuditService audit)
    {
        _repository = repository;
        _ncRepository = ncRepository;
        _planRepository = planRepository;
        _inventoryClient = inventoryClient;
        _logger = logger;
        _audit = audit;
    }

    public async Task<List<InspectionResultDto>> GetAllAsync()
    {
        var results = await _repository.GetAllAsync();
        return results.Select(MapToDto).ToList();
    }

    public async Task<InspectionResultDto?> GetByIdAsync(Guid id)
    {
        var result = await _repository.GetByIdAsync(id);
        return result is null ? null : MapToDto(result);
    }

    public async Task<InspectionResultDto> CreateAsync(CreateInspectionResultDto dto)
    {
        // Fetch the InspectionPlan to get the correct ProductID
        // (Plan defines which product is being inspected)
        var plan = await _planRepository.GetByIdAsync(dto.PlanID);
        if (plan is null)
        {
            throw new InvalidOperationException(
                $"InspectionPlan with ID {dto.PlanID} not found. Cannot create InspectionResult without valid plan.");
        }

        var entity = new InspectionResult
        {
            ResultID = Guid.NewGuid(),
            PlanID = dto.PlanID,
            WOID = dto.WOID,
            SampleID = dto.SampleID,
            TestResultsJSON = dto.TestResultsJSON,
            InspectorFK = dto.InspectorFK,
            InspectedAt = dto.InspectedAt,
            Verdict = dto.Verdict,
            EvidenceURI = dto.EvidenceURI,
            Status = dto.Status
        };

        var created = await _repository.CreateAsync(entity);

        _audit.Log(
            AuditService.Actions.Created,
            AuditService.Resources.InspectionResult,
            created.ResultID.ToString(),
            new { created.PlanID, created.WOID, verdict = created.Verdict.ToString(), status = created.Status.ToString() });

        if (dto.Verdict == InspectionVerdict.Fail)
        {
            var nc = new NonConformance
            {
                NCID = Guid.NewGuid(),
                RelatedWOID = dto.WOID,
                DetectedAt = dto.InspectedAt,
                DetectedByFK = dto.InspectorFK,
                Description = $"Auto-generated from failed inspection result {created.ResultID}",
                Severity = NCSeverity.Major,
                Disposition = null,
                // Store the held lot + product so the hold can be auto-released when this NC is closed
                CAPAJSON = System.Text.Json.JsonSerializer.Serialize(new
                {
                    lotBatch  = dto.SampleID ?? "",
                    productID = plan.ProductID
                }),
                Status = NCStatus.Open
            };
            await _ncRepository.CreateAsync(nc);

            _logger.LogInformation(
                "InspectionResult {ResultID} verdict Fail — placing lot {SampleID} (Product {ProductID}) on quality hold in Inventory",
                created.ResultID, dto.SampleID, plan.ProductID);

            // Use dedicated /lot-hold endpoint (semantic clarity)
            var holdDto = new InterServiceLotHoldDto
            {
                ProductID = plan.ProductID,
                LotBatch = dto.SampleID,
                Quantity = 1,
                PerformedByFK = dto.InspectorFK,
                ReferenceID = created.ResultID,
                Notes = $"Auto-hold from failed inspection. NC: {nc.NCID}"
            };

            // ─── Check return value — Inventory hold MUST succeed ─────────
            // If lot hold fails, NC is still recorded but we log an ERROR
            // so Quality Manager can investigate manually.
            // Audit log captures this for compliance review.
            var holdSucceeded = await _inventoryClient.PlaceLotHoldAsync(holdDto);

            if (!holdSucceeded)
            {
                _logger.LogError(
                    "CRITICAL: Inventory lot hold FAILED for InspectionResult {ResultID}, " +
                    "Product {ProductID}, Lot {SampleID}. NonConformance {NCID} was created " +
                    "but the lot may still be usable in production. " +
                    "Material Manager must manually place the lot on hold.",
                    created.ResultID, plan.ProductID, dto.SampleID, nc.NCID);

                _audit.Log(
                    AuditService.Actions.Updated,
                    AuditService.Resources.InspectionResult,
                    created.ResultID.ToString(),
                    new
                    {
                        warning = "InventoryHoldFailed",
                        ncid = nc.NCID,
                        productID = plan.ProductID,
                        lotBatch = dto.SampleID,
                        action = "Manual lot hold required"
                    });
            }
            // ──────────────────────────────────────────────────────────────
        }

        return MapToDto(created);
    }

    public async Task<InspectionResultDto?> UpdateAsync(Guid id, UpdateInspectionResultDto dto)
    {
        var entity = new InspectionResult
        {
            ResultID = id,
            PlanID = dto.PlanID,
            WOID = dto.WOID,
            SampleID = dto.SampleID,
            TestResultsJSON = dto.TestResultsJSON,
            InspectorFK = dto.InspectorFK,
            InspectedAt = dto.InspectedAt,
            Verdict = dto.Verdict,
            EvidenceURI = dto.EvidenceURI,
            Status = dto.Status
        };

        var updated = await _repository.UpdateAsync(id, entity);

        if (updated is not null)
            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.InspectionResult,
                id.ToString(),
                new { dto.PlanID, verdict = dto.Verdict.ToString(), status = dto.Status.ToString() });

        return updated is null ? null : MapToDto(updated);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        _audit.Log(
            AuditService.Actions.Deleted,
            AuditService.Resources.InspectionResult,
            id.ToString(),
            new { id });
        return await _repository.DeleteAsync(id);
    }

    // ============================================================
    // Auto-triggered from WorkExecution on WO completion.
    // Finds an Active InspectionPlan for the product and creates a
    // Pending InspectionResult that the Quality Inspector will fill in.
    // If no active plan exists, returns Triggered=false (not an error —
    // not every product needs inspection).
    // ============================================================
    public async Task<WOTriggerResultDto> TriggerOnWOCompleteAsync(WOTriggerDto dto)
    {
        // Find an Active InspectionPlan for this product
        var allPlans = await _planRepository.GetAllAsync();
        var activePlan = allPlans.FirstOrDefault(p =>
            p.ProductID == dto.ProductID &&
            p.Status == InspectionPlanStatus.Active);

        if (activePlan is null)
        {
            _logger.LogWarning(
                "No active InspectionPlan found for product {ProductID}. WO {WOID} completion not triggering inspection.",
                dto.ProductID, dto.WOID);

            return new WOTriggerResultDto
            {
                Triggered = false,
                Message = $"No active InspectionPlan exists for product {dto.ProductID}. Inspection not auto-created."
            };
        }

        // Create a Pending InspectionResult — Inspector will fill verdict later
        var entity = new InspectionResult
        {
            ResultID = Guid.NewGuid(),
            PlanID = activePlan.PlanID,
            WOID = dto.WOID,
            SampleID = dto.LotBatch,                            // Lot becomes the sample ID
            TestResultsJSON = "{}",                             // Empty until inspector fills
            InspectorFK = Guid.Empty,                           // Assigned when inspector picks it up
            InspectedAt = DateTime.UtcNow,
            Verdict = InspectionVerdict.Pass,                   // Placeholder until actual inspection
            EvidenceURI = null,
            Status = InspectionResultStatus.Pending             // ← Key flag for inspector dashboard
        };

        var created = await _repository.CreateAsync(entity);

        _audit.Log(
            AuditService.Actions.Created,
            AuditService.Resources.InspectionResult,
            created.ResultID.ToString(),
            new
            {
                created.PlanID,
                created.WOID,
                triggerSource = "WO Completion (auto)",
                status = "Pending"
            });

        _logger.LogInformation(
            "Inspection auto-triggered for WO {WOID}, Product {ProductID}, Lot {LotBatch}. ResultID: {ResultID}",
            dto.WOID, dto.ProductID, dto.LotBatch, created.ResultID);

        return new WOTriggerResultDto
        {
            ResultID = created.ResultID,
            PlanID = activePlan.PlanID,
            Triggered = true,
            Message = $"Pending inspection created for WO {dto.WOID}. Awaiting inspector verdict."
        };
    }

    private static InspectionResultDto MapToDto(InspectionResult r) => new()
    {
        ResultID = r.ResultID,
        PlanID = r.PlanID,
        WOID = r.WOID,
        SampleID = r.SampleID,
        TestResultsJSON = r.TestResultsJSON,
        InspectorFK = r.InspectorFK,
        InspectedAt = r.InspectedAt,
        Verdict = r.Verdict,
        EvidenceURI = r.EvidenceURI,
        Status = r.Status
    };
}
