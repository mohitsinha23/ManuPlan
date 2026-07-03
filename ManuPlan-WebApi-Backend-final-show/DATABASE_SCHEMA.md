# ManuPlan - Database Schema Reference

## Overview

ManuPlan uses **SQL Server 2019+** with two database instances:

- **LTIN666784\SQLEXPRESS** → IAMDB (User management)
- **LTIN689235\SQLEXPRESS** → 10 databases (All other services)

---

## IAMDB (Identity & Access Management)

### User Table
```sql
CREATE TABLE [User] (
    [UserId] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [Name] NVARCHAR(200) NOT NULL,
    [Email] NVARCHAR(255) NOT NULL UNIQUE,
    [PasswordHash] NVARCHAR(MAX) NOT NULL,
    [Role] INT NOT NULL, -- UserRoles enum: Admin=0, Planner=1, etc.
    [MFAEnabled] BIT DEFAULT 0,
    [Status] INT NOT NULL, -- UserStatus: Active=0, Inactive=1, Suspended=2
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_User_Email ON [User](Email);
CREATE INDEX IX_User_Status ON [User](Status);
```

**UserRoles Enum Values:**
```
0 = Admin
1 = Planner
2 = Supervisor
3 = Operator
4 = Quality
5 = Material
6 = Buyer
7 = Finance
8 = Auditor
9 = Maintenance
```

**UserStatus Enum Values:**
```
0 = Active
1 = Inactive
2 = Suspended
```

### AuditLog Table
```sql
CREATE TABLE [AuditLog] (
    [AuditLogId] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [UserId] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [User](UserId),
    [Action] NVARCHAR(50) NOT NULL, -- Create, Update, Delete, Login, Logout
    [ResourceType] NVARCHAR(100) NOT NULL, -- User, Product, WorkOrder, etc.
    [ResourceId] UNIQUEIDENTIFIER NULL,
    [Changes] NVARCHAR(MAX) NULL, -- JSON format
    [IPAddress] NVARCHAR(50) NULL,
    [Timestamp] DATETIME2 DEFAULT GETUTCDATE(),
    [Status] INT NOT NULL -- Success=0, Failure=1
);

-- Indexes
CREATE INDEX IX_AuditLog_UserId ON [AuditLog](UserId);
CREATE INDEX IX_AuditLog_Timestamp ON [AuditLog](Timestamp);
CREATE INDEX IX_AuditLog_ResourceType ON [AuditLog](ResourceType);
```

### Role Table
```sql
CREATE TABLE [Role] (
    [RoleId] INT PRIMARY KEY,
    [RoleName] NVARCHAR(50) NOT NULL UNIQUE,
    [Description] NVARCHAR(500),
    [IsActive] BIT DEFAULT 1,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Sample data
INSERT INTO [Role] VALUES 
(0, 'Admin', 'System Administrator with full access', 1, GETUTCDATE()),
(1, 'Planner', 'Production Planner', 1, GETUTCDATE()),
-- ... (8 more roles)
```

---

## ProductBOMDB (Product & Bill of Materials)

### Product Table
```sql
CREATE TABLE [Product] (
    [ProductID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [SKU] NVARCHAR(50) NOT NULL UNIQUE,
    [Title] NVARCHAR(255) NOT NULL,
    [Description] NVARCHAR(MAX),
    [UnitOfMeasure] NVARCHAR(20) NOT NULL, -- pieces, kg, liters, etc.
    [ProductType] INT NOT NULL, -- FinishedGood=0, SubAssembly=1, RawMaterial=2, Service=3
    [Status] INT NOT NULL, -- Active=0, Inactive=1, Discontinued=2
    [IsDeleted] BIT DEFAULT 0,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE UNIQUE INDEX IX_Product_SKU ON [Product](SKU) WHERE [IsDeleted] = 0;
CREATE INDEX IX_Product_ProductType ON [Product](ProductType);
CREATE INDEX IX_Product_Status ON [Product](Status);
```

**ProductType Enum:**
```
0 = FinishedGood
1 = SubAssembly
2 = RawMaterial
3 = Service
```

**ProductStatus Enum:**
```
0 = Active
1 = Inactive
2 = Discontinued
```

### BOM Table (Bill of Materials)
```sql
CREATE TABLE [BOM] (
    [BOMID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [ProductID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [Product](ProductID),
    [Version] NVARCHAR(20) NOT NULL, -- "1.0", "1.1", "2.0", etc.
    [LinesJSON] NVARCHAR(MAX) NOT NULL, -- JSON array of BOMLine objects
    [EffectiveFrom] DATETIME2 NOT NULL,
    [Status] INT NOT NULL, -- Draft=0, Active=1, Obsolete=2
    [IsDeleted] BIT DEFAULT 0,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_BOM_ProductID ON [BOM](ProductID);
CREATE INDEX IX_BOM_Status ON [BOM](Status);
CREATE UNIQUE INDEX IX_BOM_ProductVersion ON [BOM](ProductID, Version) 
    WHERE [IsDeleted] = 0;
```

**BOMLine JSON Structure:**
```json
[
  {
    "lineNumber": 10,
    "componentProductID": "550e8400-e29b-41d4-a716-446655440000",
    "quantity": 2.0,
    "unitOfMeasure": "pieces",
    "scrapPercentage": 0.05,
    "notes": "Quality critical component"
  },
  {
    "lineNumber": 20,
    "componentProductID": "660e8400-e29b-41d4-a716-446655440000",
    "quantity": 1.5,
    "unitOfMeasure": "kg",
    "scrapPercentage": 0.02,
    "notes": null
  }
]
```

**BOMStatus Enum:**
```
0 = Draft
1 = Active
2 = Obsolete
```

### Routing Table
```sql
CREATE TABLE [Routing] (
    [RoutingID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [ProductID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [Product](ProductID),
    [Version] NVARCHAR(20) NOT NULL,
    [OperationsJSON] NVARCHAR(MAX) NOT NULL, -- JSON array of RoutingOperation objects
    [Status] INT NOT NULL, -- Draft=0, Active=1, Obsolete=2
    [IsDeleted] BIT DEFAULT 0,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_Routing_ProductID ON [Routing](ProductID);
CREATE INDEX IX_Routing_Status ON [Routing](Status);
CREATE UNIQUE INDEX IX_Routing_ProductVersion ON [Routing](ProductID, Version) 
    WHERE [IsDeleted] = 0;
```

**RoutingOperation JSON Structure:**
```json
[
  {
    "operationNumber": 10,
    "workCenterID": "750e8400-e29b-41d4-a716-446655440000",
    "description": "Assembly",
    "setupTime": 30.0,
    "runTime": 5.0,
    "toolID": "TOOL-001",
    "notes": "Use fixture F-100"
  },
  {
    "operationNumber": 20,
    "workCenterID": "850e8400-e29b-41d4-a716-446655440000",
    "description": "Quality Inspection",
    "setupTime": 10.0,
    "runTime": 2.0,
    "toolID": null,
    "notes": "100% inspection required"
  }
]
```

### BOMLine Table (Alternative to JSON)
```sql
CREATE TABLE [BOMLine] (
    [BOMLineID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [BOMID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [BOM](BOMID),
    [LineNumber] INT NOT NULL,
    [ComponentProductID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [Product](ProductID),
    [Quantity] DECIMAL(18,4) NOT NULL,
    [UnitOfMeasure] NVARCHAR(20) NOT NULL,
    [ScrapPercentage] DECIMAL(5,2) DEFAULT 0,
    [Notes] NVARCHAR(MAX)
);

-- Indexes
CREATE INDEX IX_BOMLine_BOMID ON [BOMLine](BOMID);
CREATE INDEX IX_BOMLine_ComponentProductID ON [BOMLine](ComponentProductID);
CREATE UNIQUE INDEX IX_BOMLine_LineNumber ON [BOMLine](BOMID, LineNumber);
```

### RoutingOperation Table (Alternative to JSON)
```sql
CREATE TABLE [RoutingOperation] (
    [RoutingOperationID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [RoutingID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [Routing](RoutingID),
    [OperationNumber] INT NOT NULL,
    [WorkCenterID] UNIQUEIDENTIFIER NOT NULL,
    [Description] NVARCHAR(500),
    [SetupTime] DECIMAL(10,2), -- Minutes
    [RunTime] DECIMAL(10,2), -- Minutes per unit
    [ToolID] NVARCHAR(50),
    [Notes] NVARCHAR(MAX)
);

-- Indexes
CREATE INDEX IX_RoutingOperation_RoutingID ON [RoutingOperation](RoutingID);
CREATE UNIQUE INDEX IX_RoutingOperation_Number ON [RoutingOperation](RoutingID, OperationNumber);
```

---

## PlanningDB (Master Production Schedule & MRP)

### MPSRun Table
```sql
CREATE TABLE [MPSRun] (
    [MPSRunID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [Description] NVARCHAR(500),
    [TimeHorizon] INT NOT NULL, -- Weeks
    [Status] INT NOT NULL, -- Draft=0, Scheduled=1, Completed=2, Archived=3
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_MPSRun_Status ON [MPSRun](Status);
CREATE INDEX IX_MPSRun_CreatedBy ON [MPSRun](CreatedBy);
```

### PlannedOrder Table
```sql
CREATE TABLE [PlannedOrder] (
    [PlannedOrderID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [MPSRunID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [MPSRun](MPSRunID),
    [ProductID] UNIQUEIDENTIFIER NOT NULL,
    [PlannedQuantity] DECIMAL(18,4) NOT NULL,
    [PlannedStartDate] DATETIME2 NOT NULL,
    [PlannedDueDate] DATETIME2 NOT NULL,
    [Status] INT NOT NULL, -- Open=0, Released=1, Completed=2
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_PlannedOrder_MPSRunID ON [PlannedOrder](MPSRunID);
CREATE INDEX IX_PlannedOrder_ProductID ON [PlannedOrder](ProductID);
CREATE INDEX IX_PlannedOrder_Status ON [PlannedOrder](Status);
```

### MRPRun Table
```sql
CREATE TABLE [MRPRun] (
    [MRPRunID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [MPSRunID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [MPSRun](MPSRunID),
    [Status] INT NOT NULL, -- Scheduled=0, Running=1, Completed=2, Failed=3
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [CompletedAt] DATETIME2 NULL,
    [ErrorMessage] NVARCHAR(MAX) NULL
);

-- Indexes
CREATE INDEX IX_MRPRun_MPSRunID ON [MRPRun](MPSRunID);
CREATE INDEX IX_MRPRun_Status ON [MRPRun](Status);
```

---

## WorkExecutionDB (Work Orders & Production)

### WorkOrder Table
```sql
CREATE TABLE [WorkOrder] (
    [WOID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [ProductID] UNIQUEIDENTIFIER NOT NULL,
    [BOMVersion] NVARCHAR(20) NOT NULL,
    [RoutingVersion] NVARCHAR(20) NOT NULL,
    [QtyPlanned] DECIMAL(18,4) NOT NULL,
    [QtyCompleted] DECIMAL(18,4) DEFAULT 0,
    [StartDate] DATETIME2 NOT NULL,
    [DueDate] DATETIME2 NOT NULL,
    [ReleasedAt] DATETIME2 NULL,
    [InProgressAt] DATETIME2 NULL,
    [CompletedAt] DATETIME2 NULL,
    [ClosedAt] DATETIME2 NULL,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [Status] INT NOT NULL, -- Draft=0, Released=1, InProgress=2, Completed=3, Closed=4, Cancelled=5
    [Notes] NVARCHAR(MAX)
);

-- Indexes
CREATE INDEX IX_WorkOrder_ProductID ON [WorkOrder](ProductID);
CREATE INDEX IX_WorkOrder_Status ON [WorkOrder](Status);
CREATE INDEX IX_WorkOrder_DueDate ON [WorkOrder](DueDate);
CREATE INDEX IX_WorkOrder_CreatedBy ON [WorkOrder](CreatedBy);
```

**WorkOrderStatus Enum:**
```
0 = Draft
1 = Released
2 = InProgress
3 = Completed
4 = Closed
5 = Cancelled
```

### WorkOperation Table
```sql
CREATE TABLE [WorkOperation] (
    [WorkOperationID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [WOID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [WorkOrder](WOID),
    [OperationNumber] INT NOT NULL,
    [WorkCenterID] UNIQUEIDENTIFIER NOT NULL,
    [SequenceNumber] INT NOT NULL,
    [PlannedStartDate] DATETIME2 NOT NULL,
    [PlannedEndDate] DATETIME2 NOT NULL,
    [ActualStartDate] DATETIME2 NULL,
    [ActualEndDate] DATETIME2 NULL,
    [Status] INT NOT NULL, -- Planned=0, Ready=1, InProgress=2, Completed=3, OnHold=4
    [Notes] NVARCHAR(MAX),
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_WorkOperation_WOID ON [WorkOperation](WOID);
CREATE INDEX IX_WorkOperation_WorkCenterID ON [WorkOperation](WorkCenterID);
CREATE INDEX IX_WorkOperation_Status ON [WorkOperation](Status);
```

### ProductionLog Table
```sql
CREATE TABLE [ProductionLog] (
    [LogID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [WOID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [WorkOrder](WOID),
    [WorkOperationID] UNIQUEIDENTIFIER FOREIGN KEY REFERENCES [WorkOperation](WorkOperationID),
    [QuantityProduced] DECIMAL(18,4) NOT NULL,
    [QuantityScrap] DECIMAL(18,4) DEFAULT 0,
    [LoggedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [LoggedBy] UNIQUEIDENTIFIER NOT NULL,
    [Notes] NVARCHAR(MAX)
);

-- Indexes
CREATE INDEX IX_ProductionLog_WOID ON [ProductionLog](WOID);
CREATE INDEX IX_ProductionLog_WorkOperationID ON [ProductionLog](WorkOperationID);
CREATE INDEX IX_ProductionLog_LoggedBy ON [ProductionLog](LoggedBy);
CREATE INDEX IX_ProductionLog_LoggedAt ON [ProductionLog](LoggedAt);
```

### Metrics Table
```sql
CREATE TABLE [Metrics] (
    [MetricID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [WOID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [WorkOrder](WOID),
    [MetricType] INT NOT NULL, -- Efficiency=0, Quality=1, CycleTime=2, OEE=3
    [Value] DECIMAL(18,2) NOT NULL,
    [Unit] NVARCHAR(20), -- %, minutes, etc.
    [RecordedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [Shift] NVARCHAR(20) -- Morning, Afternoon, Night
);

-- Indexes
CREATE INDEX IX_Metrics_WOID ON [Metrics](WOID);
CREATE INDEX IX_Metrics_MetricType ON [Metrics](MetricType);
CREATE INDEX IX_Metrics_RecordedAt ON [Metrics](RecordedAt);
```

---

## InventoryDB (Stock & Inventory)

### Stock Table
```sql
CREATE TABLE [Stock] (
    [StockID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [ProductID] UNIQUEIDENTIFIER NOT NULL,
    [LocationID] UNIQUEIDENTIFIER NOT NULL,
    [QuantityOnHand] DECIMAL(18,4) NOT NULL DEFAULT 0,
    [QuantityReserved] DECIMAL(18,4) NOT NULL DEFAULT 0,
    [QuantityAvailable] DECIMAL(18,4) GENERATED ALWAYS AS 
        ([QuantityOnHand] - [QuantityReserved]) STORED,
    [LastCountDate] DATETIME2 NULL,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE UNIQUE INDEX IX_Stock_ProductLocation ON [Stock](ProductID, LocationID);
CREATE INDEX IX_Stock_QuantityOnHand ON [Stock](QuantityOnHand);
```

### Lot Table
```sql
CREATE TABLE [Lot] (
    [LotID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [ProductID] UNIQUEIDENTIFIER NOT NULL,
    [LotNumber] NVARCHAR(50) NOT NULL UNIQUE,
    [ManufactureDate] DATETIME2 NOT NULL,
    [ExpiryDate] DATETIME2 NULL,
    [QuantityReceived] DECIMAL(18,4) NOT NULL,
    [QuantityRemaining] DECIMAL(18,4) NOT NULL,
    [Status] INT NOT NULL, -- Active=0, Quarantined=1, Expired=2, Consumed=3
    [Attributes] NVARCHAR(MAX), -- JSON for custom fields
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE UNIQUE INDEX IX_Lot_LotNumber ON [Lot](LotNumber);
CREATE INDEX IX_Lot_ProductID ON [Lot](ProductID);
CREATE INDEX IX_Lot_ExpiryDate ON [Lot](ExpiryDate);
CREATE INDEX IX_Lot_Status ON [Lot](Status);
```

### StockMovement Table
```sql
CREATE TABLE [StockMovement] (
    [MovementID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [ProductID] UNIQUEIDENTIFIER NOT NULL,
    [SourceLocationID] UNIQUEIDENTIFIER NULL,
    [DestLocationID] UNIQUEIDENTIFIER NULL,
    [Quantity] DECIMAL(18,4) NOT NULL,
    [MovementType] INT NOT NULL, -- Receipt=0, Consumption=1, Transfer=2, Adjustment=3, Return=4
    [ReferenceID] UNIQUEIDENTIFIER NULL, -- Link to WO, PO, etc.
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [Status] INT NOT NULL -- Planned=0, InTransit=1, Completed=2
);

-- Indexes
CREATE INDEX IX_StockMovement_ProductID ON [StockMovement](ProductID);
CREATE INDEX IX_StockMovement_MovementType ON [StockMovement](MovementType);
CREATE INDEX IX_StockMovement_CreatedAt ON [StockMovement](CreatedAt);
CREATE INDEX IX_StockMovement_ReferenceID ON [StockMovement](ReferenceID);
```

### Location Table
```sql
CREATE TABLE [Location] (
    [LocationID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [Code] NVARCHAR(50) NOT NULL UNIQUE,
    [Description] NVARCHAR(500),
    [Type] INT NOT NULL, -- Bin=0, Rack=1, Zone=2, Warehouse=3
    [Status] INT NOT NULL, -- Active=0, Inactive=1
    [Capacity] DECIMAL(18,4) NULL,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE UNIQUE INDEX IX_Location_Code ON [Location](Code);
CREATE INDEX IX_Location_Type ON [Location](Type);
```

### CycleCount Table
```sql
CREATE TABLE [CycleCount] (
    [CycleCountID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [LocationID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [Location](LocationID),
    [PlannedDate] DATETIME2 NOT NULL,
    [CountedDate] DATETIME2 NULL,
    [Status] INT NOT NULL, -- Planned=0, InProgress=1, Completed=2, Reconciled=3
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CountedBy] UNIQUEIDENTIFIER NULL,
    [Variance] NVARCHAR(MAX), -- JSON with discrepancies
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_CycleCount_LocationID ON [CycleCount](LocationID);
CREATE INDEX IX_CycleCount_Status ON [CycleCount](Status);
CREATE INDEX IX_CycleCount_PlannedDate ON [CycleCount](PlannedDate);
```

---

## MaintenanceDB (Maintenance Management)

### MaintenancePlan Table
```sql
CREATE TABLE [MaintenancePlan] (
    [PlanID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [AssetID] UNIQUEIDENTIFIER NOT NULL,
    [PlanType] INT NOT NULL, -- Preventive=0, Predictive=1, Corrective=2
    [Frequency] INT NOT NULL, -- Daily=0, Weekly=1, Monthly=2, Quarterly=3, Annually=4, OnCondition=5
    [Description] NVARCHAR(MAX),
    [NextDueDate] DATETIME2 NOT NULL,
    [Status] INT NOT NULL, -- Active=0, Paused=1, Completed=2
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_MaintenancePlan_AssetID ON [MaintenancePlan](AssetID);
CREATE INDEX IX_MaintenancePlan_NextDueDate ON [MaintenancePlan](NextDueDate);
CREATE INDEX IX_MaintenancePlan_Status ON [MaintenancePlan](Status);
```

### MaintenanceWorkOrder Table
```sql
CREATE TABLE [MaintenanceWorkOrder] (
    [MWOID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [PlanID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [MaintenancePlan](PlanID),
    [AssetID] UNIQUEIDENTIFIER NOT NULL,
    [ScheduledDate] DATETIME2 NOT NULL,
    [CompletedDate] DATETIME2 NULL,
    [Priority] INT NOT NULL, -- Low=0, Medium=1, High=2, Critical=3
    [Description] NVARCHAR(MAX),
    [Status] INT NOT NULL, -- Planned=0, Scheduled=1, InProgress=2, Completed=3, Cancelled=4
    [CompletedBy] UNIQUEIDENTIFIER NULL,
    [Notes] NVARCHAR(MAX),
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_MaintenanceWO_PlanID ON [MaintenanceWorkOrder](PlanID);
CREATE INDEX IX_MaintenanceWO_AssetID ON [MaintenanceWorkOrder](AssetID);
CREATE INDEX IX_MaintenanceWO_Status ON [MaintenanceWorkOrder](Status);
CREATE INDEX IX_MaintenanceWO_ScheduledDate ON [MaintenanceWorkOrder](ScheduledDate);
```

### MaintenanceRequest Table
```sql
CREATE TABLE [MaintenanceRequest] (
    [RequestID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [AssetID] UNIQUEIDENTIFIER NOT NULL,
    [Description] NVARCHAR(MAX) NOT NULL,
    [Priority] INT NOT NULL, -- Low=0, Medium=1, High=2, Critical=3
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [Status] INT NOT NULL -- Open=0, InProgress=1, Completed=2, Cancelled=3
);

-- Indexes
CREATE INDEX IX_MaintenanceRequest_AssetID ON [MaintenanceRequest](AssetID);
CREATE INDEX IX_MaintenanceRequest_Status ON [MaintenanceRequest](Status);
CREATE INDEX IX_MaintenanceRequest_Priority ON [MaintenanceRequest](Priority);
```

---

## CapacityDB (Capacity Planning)

### WorkCenter Table
```sql
CREATE TABLE [WorkCenter] (
    [WorkCenterID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [Code] NVARCHAR(50) NOT NULL UNIQUE,
    [Description] NVARCHAR(500),
    [Capacity] DECIMAL(18,2) NOT NULL, -- Units/hour
    [Status] INT NOT NULL, -- Active=0, Inactive=1, Maintenance=2
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE UNIQUE INDEX IX_WorkCenter_Code ON [WorkCenter](Code);
CREATE INDEX IX_WorkCenter_Status ON [WorkCenter](Status);
```

### Resource Table
```sql
CREATE TABLE [Resource] (
    [ResourceID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [ResourceType] INT NOT NULL, -- Labor=0, Equipment=1, Tool=2
    [Name] NVARCHAR(200) NOT NULL,
    [WorkCenterID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [WorkCenter](WorkCenterID),
    [Capacity] DECIMAL(18,2) NOT NULL,
    [Status] INT NOT NULL, -- Active=0, Inactive=1
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_Resource_WorkCenterID ON [Resource](WorkCenterID);
CREATE INDEX IX_Resource_Status ON [Resource](Status);
```

### ResourceAllocation Table
```sql
CREATE TABLE [ResourceAllocation] (
    [AllocationID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [ResourceID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [Resource](ResourceID),
    [WOID] UNIQUEIDENTIFIER NOT NULL,
    [AllocationStart] DATETIME2 NOT NULL,
    [AllocationEnd] DATETIME2 NOT NULL,
    [AllocatedQuantity] DECIMAL(18,4) NOT NULL,
    [Status] INT NOT NULL, -- Planned=0, Allocated=1, InUse=2, Released=3
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_ResourceAllocation_ResourceID ON [ResourceAllocation](ResourceID);
CREATE INDEX IX_ResourceAllocation_WOID ON [ResourceAllocation](WOID);
CREATE INDEX IX_ResourceAllocation_Status ON [ResourceAllocation](Status);
```

### Shift Table
```sql
CREATE TABLE [Shift] (
    [ShiftID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [Name] NVARCHAR(50) NOT NULL, -- Morning, Afternoon, Night, Custom
    [StartTime] TIME NOT NULL,
    [EndTime] TIME NOT NULL,
    [Capacity] DECIMAL(18,2) NOT NULL,
    [IsActive] BIT DEFAULT 1,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE UNIQUE INDEX IX_Shift_Name ON [Shift](Name);
```

---

## QualityDB (Quality Management)

### InspectionPlan Table
```sql
CREATE TABLE [InspectionPlan] (
    [PlanID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [ProductID] UNIQUEIDENTIFIER NOT NULL,
    [PlanType] INT NOT NULL, -- ReceivingInspection=0, InProcessInspection=1, FinalInspection=2
    [Frequency] INT NOT NULL, -- EveryLot=0, Sample=1, Statistical=2
    [SampleSize] INT NULL,
    [PassCriteria] NVARCHAR(MAX) NOT NULL, -- JSON with pass criteria
    [Status] INT NOT NULL, -- Active=0, Inactive=1, Archived=2
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_InspectionPlan_ProductID ON [InspectionPlan](ProductID);
CREATE INDEX IX_InspectionPlan_Status ON [InspectionPlan](Status);
```

### InspectionResult Table
```sql
CREATE TABLE [InspectionResult] (
    [ResultID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [PlanID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [InspectionPlan](PlanID),
    [LotID] UNIQUEIDENTIFIER NULL,
    [InspectionDate] DATETIME2 DEFAULT GETUTCDATE(),
    [Inspector] UNIQUEIDENTIFIER NOT NULL,
    [ItemsInspected] INT NOT NULL,
    [ItemsPass] INT NOT NULL,
    [ItemsFail] INT NOT NULL,
    [Result] INT NOT NULL, -- Pass=0, Fail=1, Conditional=2
    [Notes] NVARCHAR(MAX)
);

-- Indexes
CREATE INDEX IX_InspectionResult_PlanID ON [InspectionResult](PlanID);
CREATE INDEX IX_InspectionResult_LotID ON [InspectionResult](LotID);
CREATE INDEX IX_InspectionResult_Result ON [InspectionResult](Result);
CREATE INDEX IX_InspectionResult_InspectionDate ON [InspectionResult](InspectionDate);
```

### NonConformance Table
```sql
CREATE TABLE [NonConformance] (
    [NCID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [ResultID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [InspectionResult](ResultID),
    [ProductID] UNIQUEIDENTIFIER NOT NULL,
    [Description] NVARCHAR(MAX) NOT NULL,
    [Severity] INT NOT NULL, -- Minor=0, Major=1, Critical=2
    [RootCause] NVARCHAR(MAX),
    [CorrectiveAction] NVARCHAR(MAX),
    [Status] INT NOT NULL, -- Open=0, InProgress=1, Resolved=2, Closed=3
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [DueDate] DATETIME2 NOT NULL
);

-- Indexes
CREATE INDEX IX_NonConformance_ResultID ON [NonConformance](ResultID);
CREATE INDEX IX_NonConformance_ProductID ON [NonConformance](ProductID);
CREATE INDEX IX_NonConformance_Status ON [NonConformance](Status);
CREATE INDEX IX_NonConformance_DueDate ON [NonConformance](DueDate);
```

### QualityMetrics Table
```sql
CREATE TABLE [QualityMetrics] (
    [MetricID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [PeriodStart] DATETIME2 NOT NULL,
    [PeriodEnd] DATETIME2 NOT NULL,
    [DefectRate] DECIMAL(5,2), -- Percentage
    [FirstYield] DECIMAL(5,2), -- Percentage
    [CpK] DECIMAL(10,4),
    [Trends] NVARCHAR(MAX), -- JSON with trend data
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_QualityMetrics_PeriodStart ON [QualityMetrics](PeriodStart);
```

---

## CostDB (Costing & Finance)

### CostCenter Table
```sql
CREATE TABLE [CostCenter] (
    [CostCenterID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [Code] NVARCHAR(50) NOT NULL UNIQUE,
    [Description] NVARCHAR(500),
    [Department] NVARCHAR(100),
    [BudgetAmount] DECIMAL(18,2),
    [YearMonth] NVARCHAR(7) NOT NULL, -- "2024-06"
    [Status] INT NOT NULL, -- Active=0, Closed=1
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE UNIQUE INDEX IX_CostCenter_Code ON [CostCenter](Code);
CREATE INDEX IX_CostCenter_YearMonth ON [CostCenter](YearMonth);
```

### ProductionCost Table
```sql
CREATE TABLE [ProductionCost] (
    [CostID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [WOID] UNIQUEIDENTIFIER NOT NULL,
    [CostCenterID] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [CostCenter](CostCenterID),
    [MaterialCost] DECIMAL(18,2) DEFAULT 0,
    [LaborCost] DECIMAL(18,2) DEFAULT 0,
    [OverheadCost] DECIMAL(18,2) DEFAULT 0,
    [TotalCost] DECIMAL(18,2) GENERATED ALWAYS AS 
        ([MaterialCost] + [LaborCost] + [OverheadCost]) STORED,
    [CostPerUnit] DECIMAL(18,4),
    [ActualCost] DECIMAL(18,2) NULL,
    [Variance] DECIMAL(18,2) NULL,
    [RecordedDate] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_ProductionCost_WOID ON [ProductionCost](WOID);
CREATE INDEX IX_ProductionCost_CostCenterID ON [ProductionCost](CostCenterID);
CREATE INDEX IX_ProductionCost_RecordedDate ON [ProductionCost](RecordedDate);
```

### ScrapRecord Table
```sql
CREATE TABLE [ScrapRecord] (
    [ScrapID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [WOID] UNIQUEIDENTIFIER NOT NULL,
    [ProductID] UNIQUEIDENTIFIER NOT NULL,
    [Quantity] DECIMAL(18,4) NOT NULL,
    [Reason] NVARCHAR(500) NOT NULL,
    [Cost] DECIMAL(18,2) NOT NULL,
    [RecordedBy] UNIQUEIDENTIFIER NOT NULL,
    [RecordedDate] DATETIME2 DEFAULT GETUTCDATE(),
    [Notes] NVARCHAR(MAX)
);

-- Indexes
CREATE INDEX IX_ScrapRecord_WOID ON [ScrapRecord](WOID);
CREATE INDEX IX_ScrapRecord_ProductID ON [ScrapRecord](ProductID);
CREATE INDEX IX_ScrapRecord_RecordedDate ON [ScrapRecord](RecordedDate);
```

---

## ReportDB (Reports & KPIs)

### Report Table
```sql
CREATE TABLE [Report] (
    [ReportID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [Name] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(MAX),
    [ReportType] INT NOT NULL, -- Production=0, Quality=1, Financial=2, Inventory=3, Custom=4
    [Filters] NVARCHAR(MAX), -- JSON with report filters
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [Schedule] NVARCHAR(100) NULL, -- Cron expression
    [IsPublished] BIT DEFAULT 0,
    [LastRunDate] DATETIME2 NULL
);

-- Indexes
CREATE INDEX IX_Report_ReportType ON [Report](ReportType);
CREATE INDEX IX_Report_CreatedBy ON [Report](CreatedBy);
```

### KPI Table
```sql
CREATE TABLE [KPI] (
    [KPIID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [Name] NVARCHAR(200) NOT NULL,
    [Category] INT NOT NULL, -- Production=0, Quality=1, Efficiency=2, Cost=3, Safety=4
    [Formula] NVARCHAR(MAX) NOT NULL,
    [TargetValue] DECIMAL(18,4) NOT NULL,
    [ActualValue] DECIMAL(18,4),
    [Frequency] INT NOT NULL, -- Daily=0, Weekly=1, Monthly=2, Quarterly=3, Annually=4
    [LastCalculated] DATETIME2 NULL,
    [Status] INT NOT NULL, -- OnTrack=0, AtRisk=1, Off=2, NotApplicable=3,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_KPI_Category ON [KPI](Category);
CREATE INDEX IX_KPI_Status ON [KPI](Status);
```

### AuditPackage Table
```sql
CREATE TABLE [AuditPackage] (
    [PackageID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [Description] NVARCHAR(500),
    [PeriodStart] DATETIME2 NOT NULL,
    [PeriodEnd] DATETIME2 NOT NULL,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [Data] NVARCHAR(MAX), -- JSON with aggregated audit data
    [Status] INT NOT NULL -- Draft=0, Finalized=1, Archived=2
);

-- Indexes
CREATE INDEX IX_AuditPackage_PeriodStart ON [AuditPackage](PeriodStart);
CREATE INDEX IX_AuditPackage_Status ON [AuditPackage](Status);
```

---

## NotificationDB (Notifications & Tasks)

### Notification Table
```sql
CREATE TABLE [Notification] (
    [NotificationID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [Title] NVARCHAR(200) NOT NULL,
    [Message] NVARCHAR(MAX) NOT NULL,
    [Type] INT NOT NULL, -- Info=0, Warning=1, Error=2, Success=3
    [IsRead] BIT DEFAULT 0,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [ReadAt] DATETIME2 NULL
);

-- Indexes
CREATE INDEX IX_Notification_UserId ON [Notification](UserId);
CREATE INDEX IX_Notification_IsRead ON [Notification](IsRead);
CREATE INDEX IX_Notification_CreatedAt ON [Notification](CreatedAt);
```

### Task Table
```sql
CREATE TABLE [Task] (
    [TaskID] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [Title] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(MAX),
    [AssignedTo] UNIQUEIDENTIFIER NOT NULL,
    [DueDate] DATETIME2 NOT NULL,
    [Priority] INT NOT NULL, -- Low=0, Medium=1, High=2, Critical=3
    [Status] INT NOT NULL, -- Open=0, InProgress=1, Completed=2, Cancelled=3
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
    [CompletedAt] DATETIME2 NULL
);

-- Indexes
CREATE INDEX IX_Task_AssignedTo ON [Task](AssignedTo);
CREATE INDEX IX_Task_Status ON [Task](Status);
CREATE INDEX IX_Task_DueDate ON [Task](DueDate);
CREATE INDEX IX_Task_Priority ON [Task](Priority);
```

---

## Performance Optimization Tips

### Index Strategy
- ✅ Primary keys indexed automatically
- ✅ Foreign keys should be indexed
- ✅ WHERE clause columns indexed
- ✅ JOIN columns indexed
- ✅ Soft delete filters (IsDeleted column) included in unique indexes

### Query Optimization
- Use `SELECT` specific columns, avoid `SELECT *`
- Avoid N+1 queries (eager load with `INCLUDE()`)
- Use pagination for large result sets
- Keep transaction times short
- Consider partitioning for large tables (> 1B rows)

### Backup Strategy
- Daily full backups
- Hourly transaction log backups
- Test restore procedures monthly
- Store backups off-site

---

**Database Schema Version:** 1.0  
**Last Updated:** June 2026  
**Compatibility:** SQL Server 2019+, Entity Framework Core 8.0+

