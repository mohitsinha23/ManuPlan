using Microsoft.AspNetCore.Mvc;
using ManuPlan.Inventory.Enums;
using ManuPlan.Inventory.Exceptions;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Services;
using Microsoft.AspNetCore.Authorization;

namespace ManuPlan.Inventory.Controllers;

[ApiController]
[Route("api/v1/inventory")]
[Authorize]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService       _service;
    private readonly ILocationService        _locationService;
    private readonly IMaterialMovementService _movementService;
    private readonly ILogger<InventoryController> _logger;
    private readonly IHttpClientFactory      _httpFactory;
    private readonly IConfiguration          _config;

    public InventoryController(
        IInventoryService        service,
        ILocationService         locationService,
        IMaterialMovementService movementService,
        ILogger<InventoryController> logger,
        IHttpClientFactory       httpFactory,
        IConfiguration           config)
    {
        _service         = service;
        _locationService = locationService;
        _movementService = movementService;
        _logger          = logger;
        _httpFactory     = httpFactory;
        _config          = config;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Planner,Supervisor,Material,Finance,Auditor")]
    public async Task<IActionResult> GetAll([FromQuery] int? locationId, [FromQuery] Guid? productId)
    {
        try
        {
            IEnumerable<InventoryDto> result;
            if (locationId.HasValue)
                result = await _service.GetByLocationAsync(locationId.Value);
            else if (productId.HasValue)
                result = await _service.GetByProductAsync(productId.Value);
            else
                result = await _service.GetAllAsync();
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving inventory records");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpGet("reorder-alerts")]
    [Authorize(Roles = "Admin,Planner,Material,Finance")]
    public async Task<IActionResult> GetReorderAlerts()
    {
        try
        {
            var result = await _service.GetReorderAlertsAsync();
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving reorder alerts");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Planner,Supervisor,Material,Finance,Auditor")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var result = await _service.GetByIdAsync(id);
            if (result is null)
                throw new NotFoundException($"Inventory record with ID {id} was not found.");
            return Ok(new { success = true, data = result });
        }
        catch (NotFoundException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status404NotFound,
                title: "Not Found"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving Inventory record with ID {Id}", id);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Material")]
    public async Task<IActionResult> Create([FromBody] CreateInventoryDto dto)
    {
        try
        {
            var location = await _locationService.GetByIdAsync(dto.LocationID);
            if (location is null)
                throw new ValidationException($"Location with ID {dto.LocationID} does not exist.");
            var result = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.InventoryID }, new { success = true, data = result });
        }
        catch (ValidationException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation Error"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating inventory record");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Material")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateInventoryDto dto)
    {
        try
        {
            var result = await _service.UpdateAsync(id, dto);
            if (result is null)
                throw new NotFoundException($"Inventory record with ID {id} was not found.");
            return Ok(new { success = true, data = result });
        }
        catch (NotFoundException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status404NotFound,
                title: "Not Found"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating Inventory record with ID {Id}", id);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var deleted = await _service.DeleteAsync(id);
            if (!deleted)
                throw new NotFoundException($"Inventory record with ID {id} was not found.");
            return Ok(new { success = true, data = (object?)null });
        }
        catch (NotFoundException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status404NotFound,
                title: "Not Found"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting Inventory record with ID {Id}", id);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    // Called by WorkExecution when WO is Completed
    // Internal service-to-service call
    // Routes output to correct location based on product type:
    //   - Finished products → Finished Goods Warehouse
    //   - Components       → Component Store (WIP)
    // Creates MaterialMovement record for audit trail and visibility in Material Movements page
    [HttpPost("wo-completion")]
    [Authorize(Roles = "Admin,Material,Supervisor,Operator")]
    public async Task<IActionResult> WOCompletion([FromBody] WOCompletionDto dto)
    {
        try
        {
            var allLocations = await _locationService.GetAllAsync();

            // Determine target location by product type (default Finished for backward compat)
            var isComponent = string.Equals(dto.ProductType, "Component", StringComparison.OrdinalIgnoreCase);
            var targetLocation = isComponent
                ? allLocations.FirstOrDefault(l =>
                    l.Name.Contains("Component Store", StringComparison.OrdinalIgnoreCase) ||
                    l.Name.Contains("WIP", StringComparison.OrdinalIgnoreCase))
                : allLocations.FirstOrDefault(l =>
                    l.Name.Contains("Finished Goods", StringComparison.OrdinalIgnoreCase) ||
                    l.Name.Contains("FG", StringComparison.OrdinalIgnoreCase));

            if (targetLocation == null)
            {
                var expected = isComponent ? "Component Store / WIP" : "Finished Goods Warehouse";
                throw new ValidationException(
                    $"{expected} location not found. Please create it in Location setup.");
            }

            var locationId = targetLocation.LocationID;
            var inventoryAtLocation = await _service.GetByLocationAsync(locationId);
            var existing = inventoryAtLocation.FirstOrDefault(i =>
                i.ProductID == dto.ProductID && i.LotBatch == dto.LotBatch);

            // ── Allow multiple lot batches per product per location
            // For WO Completions: each work order creates unique lot batch for traceability
            // Different from PO Receipt (supplier batches) - here we track production runs
            // FIFO consumption correctly handles multiple lots per product
            // MRP correctly sums quantities across all lots for planning

            InventoryDto inventoryRecord = null;

            if (existing != null)
            {
                var updateDto = new UpdateInventoryDto
                {
                    LocationID = existing.LocationID,
                    ProductID = existing.ProductID,
                    LotBatch = dto.LotBatch,
                    SerialNumber = existing.SerialNumber,
                    QuantityOnHand = existing.QuantityOnHand + dto.QuantityProduced,
                    QuantityReserved = existing.QuantityReserved,
                    ReorderPoint = existing.ReorderPoint
                };
                inventoryRecord = await _service.UpdateAsync(existing.InventoryID, updateDto);
            }
            else
            {
                var createDto = new CreateInventoryDto
                {
                    LocationID = locationId,
                    ProductID = dto.ProductID,
                    LotBatch = dto.LotBatch,
                    QuantityOnHand = dto.QuantityProduced,
                    QuantityReserved = 0,
                    ReorderPoint = 0
                };
                inventoryRecord = await _service.CreateAsync(createDto);
            }

            // ── Create MaterialMovement record for audit trail + visibility in Material Movements page
            var movementDto = new CreateMaterialMovementDto
            {
                ProductID = dto.ProductID,
                FromLocationID = null,
                ToLocationID = locationId,
                LotBatch = dto.LotBatch,
                Quantity = dto.QuantityProduced,
                PerformedByFK = dto.PerformedByFK,
                PerformedAt = DateTimeOffset.UtcNow,
                Reason = MaterialMovementReason.WOCompletion,
                ReferenceID = dto.WOID
            };

            try
            {
                await _movementService.CreateAsync(movementDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "MaterialMovement creation failed for WO {WOID}, Product {ProductID}. " +
                    "Inventory was updated successfully but movement record is missing. " +
                    "This may require manual reconciliation.",
                    dto.WOID, dto.ProductID);
            }

            return Ok(new { success = true, data = inventoryRecord });
        }
        catch (ValidationException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation Error");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing WO completion for product {ProductId}, WO {WOID}", dto.ProductID, dto.WOID);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error");
        }
    }

    // ============================================================
    // Called by WorkExecution when WO moves to InProgress.
    // Auto-deducts BOM components from the correct source location:
    //   - Raw components       → Raw Material Store
    //   - Component components → Component Store / WIP
    // Creates one WOIssue MaterialMovement per BOM line for traceability.
    // ============================================================
    [HttpPost("wo-consume")]
    [Authorize(Roles = "Admin,Material,Supervisor,Operator")]
    public async Task<IActionResult> WOConsume([FromBody] WOConsumeDto dto)
    {
        try
        {
            // Idempotency guard — if WOIssue movements already exist for this WO, a prior call
            // already consumed the materials. Return success so retries and duplicate requests are safe.
            if (await _movementService.ExistsForWOAsync(dto.WOID))
            {
                _logger.LogInformation(
                    "WO {WOID} materials already consumed — skipping duplicate consume request", dto.WOID);
                return Ok(new { success = true, data = new { woid = dto.WOID, consumed = new List<object>(), note = "Already processed" } });
            }

            if (dto.BOMLines == null || dto.BOMLines.Count == 0)
                throw new ValidationException("BOM lines are required to consume materials.");

            var allLocations = await _locationService.GetAllAsync();
            var rawStore = allLocations.FirstOrDefault(l =>
                l.Name.Contains("Raw Material", StringComparison.OrdinalIgnoreCase));
            var compStore = allLocations.FirstOrDefault(l =>
                l.Name.Contains("Component Store", StringComparison.OrdinalIgnoreCase) ||
                l.Name.Contains("WIP", StringComparison.OrdinalIgnoreCase));

            if (rawStore == null)
                throw new ValidationException("Raw Material Store not found in Location setup.");

            var consumed = new List<object>();

            foreach (var line in dto.BOMLines)
            {
                var isComponent = string.Equals(line.ComponentType, "Component", StringComparison.OrdinalIgnoreCase);
                var sourceLocation = isComponent ? compStore : rawStore;

                if (sourceLocation == null)
                    throw new ValidationException(
                        $"Component Store not found — required for component {line.ComponentID}.");

                // Find ALL lot records for this component at source location (FIFO order)
                var inventoryRecords = (await _service.GetByLocationAsync(sourceLocation.LocationID))
                    .Where(i => i.ProductID == line.ComponentID)
                    .OrderBy(i => i.InventoryID)
                    .ToList();

                if (!inventoryRecords.Any())
                    throw new ValidationException(
                        $"No inventory found for component {line.ComponentID} at {sourceLocation.Name}.");

                var totalAvailable = inventoryRecords.Sum(i => i.QuantityOnHand);
                if (totalAvailable < line.Quantity)
                    throw new ValidationException(
                        $"Insufficient stock for component {line.ComponentID}. " +
                        $"Required: {line.Quantity}, Available: {totalAvailable}.");

                // Deduct FIFO across lots
                var remaining = line.Quantity;
                foreach (var rec in inventoryRecords)
                {
                    if (remaining <= 0) break;
                    var deduct = Math.Min(rec.QuantityOnHand, remaining);
                    remaining -= deduct;

                    var updateDto = new UpdateInventoryDto
                    {
                        LocationID        = rec.LocationID,
                        ProductID         = rec.ProductID,
                        LotBatch          = rec.LotBatch,
                        SerialNumber      = rec.SerialNumber,
                        QuantityOnHand    = rec.QuantityOnHand - deduct,
                        QuantityReserved  = rec.QuantityReserved,
                        ReorderPoint      = rec.ReorderPoint
                    };
                    await _service.UpdateAsync(rec.InventoryID, updateDto);

                    // Record WOIssue movement per lot for traceability
                    var movement = new CreateMaterialMovementDto
                    {
                        ProductID      = line.ComponentID,
                        FromLocationID = sourceLocation.LocationID,
                        ToLocationID   = null,
                        LotBatch       = rec.LotBatch,
                        Quantity       = deduct,
                        PerformedByFK  = dto.PerformedByFK,
                        PerformedAt    = DateTimeOffset.UtcNow,
                        Reason         = MaterialMovementReason.WOIssue,
                        ReferenceID    = dto.WOID
                    };
                    await _movementService.CreateAsync(movement);

                    consumed.Add(new
                    {
                        componentID      = line.ComponentID,
                        quantityConsumed = deduct,
                        fromLocation     = sourceLocation.Name,
                        lotBatch         = rec.LotBatch
                    });
                }
            }

            _logger.LogInformation(
                "WO {WOID} consumed {Count} BOM components",
                dto.WOID, consumed.Count);

            // Fire-and-forget: notify Material Handler + Admin that materials issued
            _ = SendMaterialsIssuedNotificationAsync(dto.WOID, dto.ProductID, consumed.Count);

            return Ok(new { success = true, data = new { woid = dto.WOID, consumed } });
        }
        catch (ValidationException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation Error");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error consuming materials for WO {WOID}", dto.WOID);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error");
        }
    }

    // ============================================================
    // Called when supplier delivers material against a PO.
    // Adds raw material to Raw Material Store and creates GoodsReceipt movement.
    // ============================================================
    [HttpPost("po-receipt")]
    [Authorize(Roles = "Admin,Material")]
    public async Task<IActionResult> POReceipt([FromBody] POReceiptDto dto)
    {
        try
        {
            if (dto.Quantity <= 0)
                throw new ValidationException("Quantity must be greater than zero.");
            if (string.IsNullOrWhiteSpace(dto.LotBatch))
                throw new ValidationException("LotBatch is required for goods receipt.");

            var allLocations = await _locationService.GetAllAsync();
            var rawStore = allLocations.FirstOrDefault(l =>
                l.Name.Contains("Raw Material", StringComparison.OrdinalIgnoreCase));

            if (rawStore == null)
                throw new ValidationException("Raw Material Store not found in Location setup.");

            // Validate: Check if same product exists at this location with DIFFERENT lot
            var allAtLocation = (await _service.GetByLocationAsync(rawStore.LocationID)).ToList();
            var sameProductDifferentLot = allAtLocation.FirstOrDefault(i =>
                i.ProductID == dto.ProductID && i.LotBatch != dto.LotBatch);

            if (sameProductDifferentLot != null)
                throw new ValidationException(
                    $"Product already exists at this location with a different lot batch (Existing: {sameProductDifferentLot.LotBatch}). " +
                    $"Each product can only have one lot per location.");

            // Check if inventory record exists for same product + lot at this location
            var existing = allAtLocation.FirstOrDefault(i =>
                i.ProductID == dto.ProductID && i.LotBatch == dto.LotBatch);

            InventoryDto? inventoryResult;
            if (existing != null)
            {
                // Add to existing lot quantity
                var updateDto = new UpdateInventoryDto
                {
                    LocationID = existing.LocationID,
                    ProductID = existing.ProductID,
                    LotBatch = existing.LotBatch,
                    SerialNumber = existing.SerialNumber,
                    QuantityOnHand = existing.QuantityOnHand + dto.Quantity,
                    QuantityReserved = existing.QuantityReserved,
                    ReorderPoint = existing.ReorderPoint
                };
                inventoryResult = await _service.UpdateAsync(existing.InventoryID, updateDto);
            }
            else
            {
                // Create new inventory record
                var createDto = new CreateInventoryDto
                {
                    LocationID = rawStore.LocationID,
                    ProductID = dto.ProductID,
                    LotBatch = dto.LotBatch,
                    QuantityOnHand = dto.Quantity,
                    QuantityReserved = 0,
                    ReorderPoint = 0
                };
                inventoryResult = await _service.CreateAsync(createDto);
            }

            // Record GoodsReceipt movement (no source location, destination = Raw Material Store)
            var movement = new CreateMaterialMovementDto
            {
                ProductID = dto.ProductID,
                FromLocationID = null,
                ToLocationID = rawStore.LocationID,
                LotBatch = dto.LotBatch,
                Quantity = dto.Quantity,
                PerformedByFK = dto.PerformedByFK,
                PerformedAt = DateTimeOffset.UtcNow,
                Reason = MaterialMovementReason.GoodsReceipt,
                ReferenceID = dto.ReferenceID
            };
            await _movementService.CreateAsync(movement);

            _logger.LogInformation(
                "PO Receipt: {Quantity} units of product {ProductID} added to {Location} (Lot: {LotBatch})",
                dto.Quantity, dto.ProductID, rawStore.Name, dto.LotBatch);

            // Fire-and-forget: notify Planners that stock has been fulfilled
            _ = SendStockFulfilledNotificationAsync(dto.ProductID, dto.Quantity, rawStore.Name);

            return Ok(new
            {
                success = true,
                data = new
                {
                    inventory = inventoryResult,
                    location = rawStore.Name,
                    lotBatch = dto.LotBatch,
                    quantity = dto.Quantity
                }
            });
        }
        catch (ValidationException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation Error");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing PO receipt for product {ProductID}", dto.ProductID);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error");
        }
    }

    // ─── Private: Fire-and-forget notification when materials issued for WO ─────
    private Task SendMaterialsIssuedNotificationAsync(
        Guid   woid,
        Guid   productId,
        int    componentCount)
    {
        return Task.Run(async () =>
        {
            try
            {
                var token      = Request.Headers["Authorization"]
                                 .ToString().Replace("Bearer ", "");
                var notifUrl   = _config["NotificationService:Url"]
                                 ?? "http://localhost:5011";
                var shortWoid  = woid.ToString()
                                 .Replace("-", "").ToUpper()[..6];

                var client = _httpFactory.CreateClient();
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                // Notify Material Handler
                var matPayload = System.Text.Json.JsonSerializer.Serialize(new
                {
                    targetRole = "Material",
                    entityID   = woid.ToString(),
                    message    = $"Materials issued for Work Order [{shortWoid}]. " +
                                 $"{componentCount} components deducted from inventory. " +
                                 $"Production can now begin.",
                    category   = "Inventory",
                    severity   = "Info"
                });
                await client.PostAsync($"{notifUrl}/api/notifications/role",
                    new StringContent(matPayload, System.Text.Encoding.UTF8, "application/json"));

                // Notify Admin
                var adminPayload = System.Text.Json.JsonSerializer.Serialize(new
                {
                    targetRole = "Admin",
                    entityID   = woid.ToString(),
                    message    = $"Stock issued for WO [{shortWoid}] — " +
                                 $"{componentCount} components consumed from inventory.",
                    category   = "Inventory",
                    severity   = "Info"
                });
                await client.PostAsync($"{notifUrl}/api/notifications/role",
                    new StringContent(adminPayload, System.Text.Encoding.UTF8, "application/json"));

                _logger.LogInformation(
                    "Materials issued notifications sent for WO {WOID}", woid);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Materials issued notification failed for WO {WOID}. Main flow unaffected.", woid);
            }
        });
    }

    // ─── Private: Fire-and-forget notification to Planner on stock receipt ──────
    private Task SendStockFulfilledNotificationAsync(
        Guid   productID,
        decimal quantity,
        string  locationName)
    {
        return Task.Run(async () =>
        {
            try
            {
                var token      = Request.Headers["Authorization"]
                                 .ToString().Replace("Bearer ", "");
                var notifUrl   = _config["NotificationService:Url"]
                                 ?? "http://localhost:5011";

                var payload = new
                {
                    targetRole = "Planner",
                    entityID   = productID.ToString(),
                    message    = $"Stock replenished: {quantity} units of product " +
                                 $"{productID} added to {locationName}. " +
                                 $"Purchase Order can now be marked as complete.",
                    category   = "Inventory",
                    severity   = "Info"
                };

                var json    = System.Text.Json.JsonSerializer.Serialize(payload);
                var content = new StringContent(
                    json, System.Text.Encoding.UTF8, "application/json");

                var client  = _httpFactory.CreateClient();
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                await client.PostAsync(
                    $"{notifUrl}/api/notifications/role", content);

                _logger.LogInformation(
                    "Stock fulfilled notification sent to Planners for product {ProductID}",
                    productID);
            }
            catch (Exception ex)
            {
                // Notification failure must never block the PO receipt
                _logger.LogWarning(ex,
                    "Stock fulfilled notification failed for product {ProductID}. " +
                    "PO receipt was successful.",
                    productID);
            }
        });
    }

    // ============================================================
    // Called by Quality module when an inspection fails.
    // Places a specific lot on quality hold (creates QualityHold movement).
    // The lot remains in its location but is flagged via the movement record.
    // ============================================================
    [HttpPost("lot-hold")]
    [Authorize(Roles = "Admin,Quality,Material")]
    public async Task<IActionResult> LotHold([FromBody] LotHoldDto dto)
    {
        try
        {
            if (dto.Quantity <= 0)
                throw new ValidationException("Quantity must be greater than zero.");
            if (string.IsNullOrWhiteSpace(dto.LotBatch))
                throw new ValidationException("LotBatch is required for quality hold.");

            // Find inventory record for this product + lot (search all locations)
            var inventoryRecords = await _service.GetByProductAsync(dto.ProductID);
            var lotRecord = inventoryRecords.FirstOrDefault(i => i.LotBatch == dto.LotBatch);

            if (lotRecord == null)
                throw new ValidationException(
                    $"No inventory record found for product {dto.ProductID} with lot {dto.LotBatch}.");

            // Record QualityHold movement — this is the marker that the lot is on hold
            var movement = new CreateMaterialMovementDto
            {
                ProductID = dto.ProductID,
                FromLocationID = lotRecord.LocationID,
                ToLocationID = lotRecord.LocationID,  // Lot stays at same physical location
                LotBatch = dto.LotBatch,
                Quantity = dto.Quantity,
                PerformedByFK = dto.PerformedByFK,
                PerformedAt = DateTimeOffset.UtcNow,
                Reason = MaterialMovementReason.QualityHold,
                ReferenceID = dto.ReferenceID
            };
            await _movementService.CreateAsync(movement);

            _logger.LogWarning(
                "Quality Hold placed: Product {ProductID} Lot {LotBatch} ({Quantity} units) at {Location}. Reference: {ReferenceID}",
                dto.ProductID, dto.LotBatch, dto.Quantity, lotRecord.LocationName, dto.ReferenceID);

            return Ok(new
            {
                success = true,
                data = new
                {
                    productID = dto.ProductID,
                    lotBatch = dto.LotBatch,
                    quantity = dto.Quantity,
                    location = lotRecord.LocationName,
                    referenceID = dto.ReferenceID,
                    notes = dto.Notes,
                    heldAt = DateTimeOffset.UtcNow
                }
            });
        }
        catch (ValidationException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation Error");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error placing quality hold on lot {LotBatch} for product {ProductID}", dto.LotBatch, dto.ProductID);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error");
        }
    }

    // ============================================================
    // Release a quality hold on a lot — reverses the active QualityHold
    // movement(s) for the given lot, changing their status to Reversed.
    // Called when a NonConformance is closed/resolved, or manually.
    // ============================================================
    [HttpPost("lot-release")]
    [Authorize(Roles = "Admin,Quality,Material")]
    public async Task<IActionResult> LotRelease([FromBody] LotHoldDto dto)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.LotBatch))
                throw new ValidationException("LotBatch is required to release a quality hold.");

            var movements = await _movementService.GetByLotBatchAsync(dto.LotBatch);
            var activeHolds = movements
                .Where(m => m.Reason == MaterialMovementReason.QualityHold
                         && m.Status == MaterialMovementStatus.Posted)
                .ToList();

            if (activeHolds.Count == 0)
                return Ok(new { success = true, data = new { lotBatch = dto.LotBatch, released = 0, note = "No active quality hold found." } });

            var released = 0;
            foreach (var hold in activeHolds)
            {
                await _movementService.ReverseAsync(hold.MoveID);
                released++;
            }

            _logger.LogInformation(
                "Quality hold released for lot {LotBatch} — {Count} hold movement(s) reversed.",
                dto.LotBatch, released);

            return Ok(new { success = true, data = new { lotBatch = dto.LotBatch, released } });
        }
        catch (ValidationException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation Error");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error releasing quality hold for lot {LotBatch}", dto.LotBatch);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error");
        }
    }
}
