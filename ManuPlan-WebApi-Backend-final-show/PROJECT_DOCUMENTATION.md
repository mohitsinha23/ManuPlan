# ManuPlan - Manufacturing Planning & Execution System
## Comprehensive Project Documentation

**Project Owner:** Divyansh Saxena  
**Current Status:** Backend Frozen | Frontend in Development  
**Technology Stack:** .NET 8 Microservices + Angular/React Frontend  
**Last Updated:** June 2026

---

## 📋 Table of Contents

1. [Project Overview](#project-overview)
2. [System Architecture](#system-architecture)
3. [Backend Services](#backend-services)
4. [API Gateway & Routing](#api-gateway--routing)
5. [Authentication & Authorization](#authentication--authorization)
6. [Database Schema Overview](#database-schema-overview)
7. [API Endpoints Reference](#api-endpoints-reference)
8. [Frontend Architecture](#frontend-architecture)
9. [Development Setup](#development-setup)
10. [Known Gaps & Limitations](#known-gaps--limitations)

---

## 1. Project Overview

ManuPlan is a comprehensive manufacturing planning and execution system designed to handle:

- **Production Planning** - MPS/MRP planning and forecasting
- **Product Management** - BOMs, Routings, Product hierarchies
- **Work Execution** - Work orders, operations, production logging
- **Inventory Management** - Stock tracking, lot management, cycle counts
- **Quality Management** - Inspection plans, non-conformances, results
- **Capacity Planning** - Resource allocation, work center management
- **Maintenance** - Preventive and corrective maintenance tracking
- **Cost Analysis** - Production costs, scrap tracking, cost centers
- **Reporting & Analytics** - KPIs, audit packages, custom reports
- **Notifications** - Task notifications, audit logging

### Target Users

The system supports **10 user roles** with different permission levels:
- **Admin** - System administration, configuration
- **Planner** - Production planning, MRP/MPS runs
- **Supervisor** - Work order management, resource oversight
- **Operator** - Production logging, work execution
- **Quality** - Inspection, non-conformance recording
- **Material** - Inventory management, stock movements
- **Buyer** - Purchasing, sourcing
- **Finance** - Cost tracking, reporting
- **Auditor** - Audit logging, compliance
- **Maintenance** - Maintenance plan management

---

## 2. System Architecture

### High-Level Architecture Diagram

```
┌─────────────────────────────────────────────────────────────────┐
│                        FRONTEND (Port 4200)                      │
│         Angular/React Web Application                            │
│  ┌──────────────────────────────────────────────────────────┐   │
│  │ Dashboard | Planning | Execution | Inventory | Quality  │   │
│  │ Maintenance | Capacity | Reports | Admin                 │   │
│  └──────────────────────────────────────────────────────────┘   │
└──────────────────────────────┬──────────────────────────────────┘
                               │ HTTPS/JWT Bearer
                               ▼
┌─────────────────────────────────────────────────────────────────┐
│         API GATEWAY (Port 5000) - Ocelot                         │
│  ┌──────────────────────────────────────────────────────────┐   │
│  │ Route Aggregation | JWT Validation | CORS | Swagger Docs│   │
│  └──────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────┘
    │      │       │       │        │       │       │       │      │
    │      │       │       │        │       │       │       │      │
    ▼      ▼       ▼       ▼        ▼       ▼       ▼       ▼      ▼
   5001   5002    5003    5004     5005    5006    5007    5008   5009
   ┌─────────────────────────────────────────────────────────────┐
   │                    MICROSERVICES LAYER                       │
   │                                                              │
   │ IAM   Product MPS  Work    Inventory Maintenance Capacity  │
   │      BOM   &MRP  Execution                                 │
   │      │     │     │         │        │        │           │
   │ User│Prod │Plan │Orders   │Stock   │Plans   │Resources  │
   │ Auth│BOM  │Run  │Logs     │Mvmt    │Requests│Allocate   │
   │ Role│Rout │      │         │Counts  │        │           │
   │ Audi│     │      │         │        │        │           │
   │      │     │      │         │        │        │           │
   └─────────────────────────────────────────────────────────────┘
    │      │       │       │        │       │       │       │      │
    └──────┴───────┴───────┴────────┴───────┴───────┴───────┴──────┘
                               │
    ┌──────────────────────────┴──────────────────────────┐
    │                   SQL SERVER                         │
    │  ┌────────────────────────────────────────────────┐ │
    │  │ IAMDB | ProductBOMDB | PlanningDB | ExecDB | │ │
    │  │ InventoryDB | MaintenanceDB | CapacityDB    │ │
    │  │ QualityDB | CostDB | ReportDB               │ │
    │  └────────────────────────────────────────────────┘ │
    └────────────────────────────────────────────────────┘
```

### Technology Stack

**Backend:**
- **Framework:** .NET 8 / C#
- **API Gateway:** Ocelot (API gateway routing)
- **API Documentation:** Swagger/OpenAPI
- **Authentication:** JWT Bearer Tokens
- **Database:** SQL Server 2019+
- **ORM:** Entity Framework Core

**Frontend:**
- **Framework:** Angular or React (To be confirmed)
- **State Management:** NgRx / Redux (To be confirmed)
- **UI Components:** Custom Design System (Frozen Specs)
- **Styling:** CSS/SCSS with Design Tokens
- **Package Manager:** NPM

---

## 3. Backend Services

### 3.1 IAM Module (Identity & Access Management)
**Port:** 5001  
**Database:** IAMDB

**Purpose:** User authentication, authorization, role management, and audit logging.

**Key Entities:**
```
User
├─ UserId (GUID)
├─ Name (string)
├─ Email (string)
├─ PasswordHash (string, bcrypt)
├─ Role (UserRoles enum)
├─ MFAEnabled (bool)
├─ Status (UserStatus: Active|Inactive|Suspended)
├─ CreatedAt (DateTime)
└─ UpdatedAt (DateTime)

AuditLog
├─ AuditLogId (GUID)
├─ UserId (GUID, FK)
├─ Action (string: Create|Update|Delete|Login|Logout)
├─ ResourceType (string: User|Product|WorkOrder|etc)
├─ ResourceId (GUID)
├─ Changes (JSON)
├─ IPAddress (string)
├─ Timestamp (DateTime)
└─ Status (Success|Failure)
```

**Key Controllers & Endpoints:**

| Endpoint | Method | Purpose | Auth |
|----------|--------|---------|------|
| `/IAM/auth/login` | POST | Authenticate user | ❌ |
| `/IAM/auth/logout` | POST | Logout user | ✅ |
| `/IAM/auth/verify-otp` | POST | OTP verification | ❌ |
| `/IAM/users/all` | GET | List all users | ✅ |
| `/IAM/users/details/{id}` | GET | Get user details | ✅ |
| `/IAM/users/post` | POST | Create new user | ✅ |
| `/IAM/users/update/{id}` | PUT | Update user | ✅ |
| `/IAM/users/delete/{id}` | DELETE | Delete user | ✅ |

---

### 3.2 Product BOM Module
**Port:** 5002  
**Database:** ProductBOMDB

**Purpose:** Manage products, Bills of Materials (BOMs), and process routings.

**Key Entities:**
```
Product
├─ ProductID (GUID)
├─ SKU (string, unique)
├─ Title (string)
├─ Description (string)
├─ UnitOfMeasure (string: pieces|kg|liters|etc)
├─ ProductType (enum: FinishedGood|SubAssembly|RawMaterial|Service)
├─ Status (enum: Active|Inactive|Discontinued)
├─ IsDeleted (bool, soft delete)
├─ CreatedAt (DateTime)
└─ UpdatedAt (DateTime)

BOM (Bill of Materials)
├─ BOMID (GUID)
├─ ProductID (GUID, FK)
├─ Product (Navigation)
├─ Version (string: "1.0", "1.1", etc)
├─ LinesJSON (string, JSON array of BOMLine objects)
├─ EffectiveFrom (DateTime)
├─ Status (enum: Draft|Active|Obsolete)
├─ IsDeleted (bool)
├─ CreatedAt (DateTime)
└─ UpdatedAt (DateTime)

BOMLine (represented in LinesJSON)
├─ LineNumber (int)
├─ ComponentProductID (GUID)
├─ Quantity (decimal)
├─ UnitOfMeasure (string)
├─ ScrapPercentage (decimal: 0.05 = 5%)
└─ Notes (string)

Routing
├─ RoutingID (GUID)
├─ ProductID (GUID, FK)
├─ Product (Navigation)
├─ Version (string)
├─ OperationsJSON (string, JSON array of RoutingOperation objects)
├─ Status (enum: Draft|Active|Obsolete)
├─ IsDeleted (bool)
├─ CreatedAt (DateTime)
└─ UpdatedAt (DateTime)

RoutingOperation (represented in OperationsJSON)
├─ OperationNumber (int: 10, 20, 30...)
├─ WorkCenterID (GUID, FK to CapacityPlanning.WorkCenter)
├─ Description (string)
├─ SetupTime (decimal, minutes)
├─ RunTime (decimal, minutes/unit)
├─ ToolID (string, optional)
└─ Notes (string)
```

**Key Controllers & Endpoints:**

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/api/products` | GET | List all products |
| `/api/products` | POST | Create product |
| `/api/products/{id}` | GET | Get product details |
| `/api/products/{id}` | PUT | Update product |
| `/api/products/{id}` | DELETE | Delete product |
| `/api/boms` | GET | List BOMs |
| `/api/boms` | POST | Create BOM |
| `/api/boms/{id}` | PUT | Update BOM |
| `/api/routings` | GET | List routings |
| `/api/routings` | POST | Create routing |
| `/api/routings/{id}` | PUT | Update routing |

---

### 3.3 MPS & MRP Module
**Port:** 5003  
**Database:** PlanningDB

**Purpose:** Master Production Schedule (MPS) and Material Requirements Planning (MRP) calculations.

**Key Entities:**
```
MPSRun
├─ MPSRunID (GUID)
├─ Description (string)
├─ TimeHorizon (int, weeks)
├─ Status (enum: Draft|Scheduled|Completed|Archived)
├─ CreatedBy (GUID, FK User)
├─ CreatedAt (DateTime)
└─ PlannedOrders (ICollection)

PlannedOrder
├─ PlannedOrderID (GUID)
├─ MPSRunID (GUID, FK)
├─ ProductID (GUID, FK)
├─ PlannedQuantity (decimal)
├─ PlannedStartDate (DateTime)
├─ PlannedDueDate (DateTime)
└─ Status (enum: Open|Released|Completed)

MRPRun
├─ MRPRunID (GUID)
├─ MPSRunID (GUID, FK)
├─ Status (enum: Scheduled|Running|Completed)
├─ CreatedAt (DateTime)
└─ CompletedAt (DateTime, nullable)
```

**Key Controllers & Endpoints:**

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/Planning/mps` | GET | List MPS runs |
| `/Planning/mps` | POST | Create MPS run |
| `/Planning/mps/{id}` | GET | Get MPS details |
| `/Planning/mps/{id}/run` | POST | Execute MPS |
| `/Planning/mrp` | GET | List MRP runs |
| `/Planning/mrp` | POST | Create MRP run |
| `/Planning/mrp/{id}/execute` | POST | Execute MRP |
| `/Planning/planned-orders` | GET | List planned orders |

---

### 3.4 Work Execution Module
**Port:** 5004  
**Database:** WorkExecutionDB

**Purpose:** Track work orders, production operations, and production logging.

**Key Entities:**
```
WorkOrder
├─ WOID (GUID)
├─ ProductID (GUID, FK Product)
├─ BOMVersion (string)
├─ RoutingVersion (string)
├─ QtyPlanned (decimal)
├─ QtyCompleted (decimal)
├─ StartDate (DateTime)
├─ DueDate (DateTime)
├─ ReleasedAt (DateTime, nullable)
├─ InProgressAt (DateTime, nullable)
├─ CompletedAt (DateTime, nullable)
├─ ClosedAt (DateTime, nullable)
├─ Status (enum: Draft|Released|InProgress|Completed|Closed|Cancelled)
├─ CreatedBy (GUID, FK User)
├─ CreatedAt (DateTime)
├─ Operations (ICollection<WorkOperation>)
└─ ProductionLogs (ICollection<ProductionLog>)

WorkOperation
├─ WorkOperationID (GUID)
├─ WOID (GUID, FK)
├─ OperationNumber (int)
├─ WorkCenterID (GUID)
├─ SequenceNumber (int)
├─ PlannedStartDate (DateTime)
├─ PlannedEndDate (DateTime)
├─ ActualStartDate (DateTime, nullable)
├─ ActualEndDate (DateTime, nullable)
├─ Status (enum: Planned|Ready|InProgress|Completed|OnHold)
└─ Notes (string)

ProductionLog
├─ LogID (GUID)
├─ WOID (GUID, FK)
├─ WorkOperationID (GUID, FK)
├─ QuantityProduced (decimal)
├─ QuantityScrap (decimal)
├─ LoggedAt (DateTime)
├─ LoggedBy (GUID, FK User)
└─ Notes (string)

Metrics (for real-time tracking)
├─ MetricID (GUID)
├─ WOID (GUID, FK)
├─ MetricType (enum: Efficiency|Quality|CycleTime|etc)
├─ Value (decimal)
├─ RecordedAt (DateTime)
└─ Shift (string)
```

**Key Controllers & Endpoints:**

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/WorkExecution/work-orders` | GET | List work orders |
| `/WorkExecution/work-orders` | POST | Create work order |
| `/WorkExecution/work-orders/{id}` | GET | Get WO details |
| `/WorkExecution/work-orders/{id}` | PUT | Update WO |
| `/WorkExecution/work-operations` | GET | List operations |
| `/WorkExecution/work-operations` | POST | Create operation |
| `/WorkExecution/production-logs` | POST | Log production |
| `/WorkExecution/metrics` | GET | Get metrics |

---

### 3.5 Inventory Module
**Port:** 5005  
**Database:** InventoryDB

**Purpose:** Manage inventory, stock movements, lot tracking, and cycle counts.

**Key Entities:**
```
Stock
├─ StockID (GUID)
├─ ProductID (GUID, FK)
├─ LocationID (GUID, FK)
├─ QuantityOnHand (decimal)
├─ QuantityReserved (decimal)
├─ QuantityAvailable (decimal)
├─ LastCountDate (DateTime)
├─ CreatedAt (DateTime)
└─ UpdatedAt (DateTime)

Lot
├─ LotID (GUID)
├─ ProductID (GUID, FK)
├─ LotNumber (string, unique)
├─ ManufactureDate (DateTime)
├─ ExpiryDate (DateTime)
├─ QuantityReceived (decimal)
├─ QuantityRemaining (decimal)
├─ Status (enum: Active|Quarantined|Expired|Consumed)
└─ Attributes (JSON, custom fields)

StockMovement
├─ MovementID (GUID)
├─ ProductID (GUID, FK)
├─ SourceLocationID (GUID, FK)
├─ DestLocationID (GUID, FK)
├─ Quantity (decimal)
├─ MovementType (enum: Receipt|Consumption|Transfer|Adjustment|Return)
├─ ReferenceID (GUID, link to WO/PO)
├─ CreatedBy (GUID, FK User)
├─ CreatedAt (DateTime)
└─ Status (enum: Planned|InTransit|Completed)

Location
├─ LocationID (GUID)
├─ Code (string, unique)
├─ Description (string)
├─ Type (enum: Bin|Rack|Zone|Warehouse)
├─ Status (enum: Active|Inactive)
└─ Capacity (decimal, optional)

CycleCount
├─ CycleCOuntID (GUID)
├─ LocationID (GUID, FK)
├─ PlannedDate (DateTime)
├─ CountedDate (DateTime, nullable)
├─ Status (enum: Planned|InProgress|Completed|Reconciled)
├─ CreatedBy (GUID, FK User)
├─ CountedBy (GUID, FK User, nullable)
└─ Variance (JSON, discrepancies)
```

**Key Controllers & Endpoints:**

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/api/v1/inventory/stock` | GET | List stock |
| `/api/v1/inventory/stock` | POST | Create stock entry |
| `/api/v1/inventory/movements` | GET | List movements |
| `/api/v1/inventory/movements` | POST | Create movement |
| `/api/v1/lot-thresholds` | GET | List lot thresholds |
| `/api/v1/stock-alerts` | GET | Get stock alerts |
| `/api/v1/cycle-counts` | GET | List cycle counts |

---

### 3.6 Maintenance Module
**Port:** 5006  
**Database:** MaintenanceDB

**Purpose:** Manage preventive and corrective maintenance activities.

**Key Entities:**
```
MaintenancePlan
├─ PlanID (GUID)
├─ AssetID (GUID, FK to equipment)
├─ PlanType (enum: Preventive|Predictive|Corrective)
├─ Frequency (enum: Daily|Weekly|Monthly|Quarterly|Annually|OnCondition)
├─ NextDueDate (DateTime)
├─ Status (enum: Active|Paused|Completed)
├─ CreatedAt (DateTime)
└─ UpdatedAt (DateTime)

MaintenanceWorkOrder
├─ MWOID (GUID)
├─ PlanID (GUID, FK)
├─ AssetID (GUID, FK)
├─ ScheduledDate (DateTime)
├─ CompletedDate (DateTime, nullable)
├─ Priority (enum: Low|Medium|High|Critical)
├─ Status (enum: Planned|Scheduled|InProgress|Completed|Cancelled)
├─ CompletedBy (GUID, FK User, nullable)
└─ Notes (string)

MaintenanceRequest
├─ RequestID (GUID)
├─ AssetID (GUID, FK)
├─ Description (string)
├─ Priority (enum: Low|Medium|High|Critical)
├─ CreatedBy (GUID, FK User)
├─ CreatedAt (DateTime)
└─ Status (enum: Open|InProgress|Completed|Cancelled)
```

**Key Controllers & Endpoints:**

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/api/v1/maintenance/plans` | GET | List maintenance plans |
| `/api/v1/maintenance/plans` | POST | Create plan |
| `/api/v1/maintenance/work-orders` | GET | List maintenance WOs |
| `/api/v1/maintenance/work-orders` | POST | Create maintenance WO |
| `/api/v1/maintenance/requests` | GET | List maintenance requests |

---

### 3.7 Capacity Planning Module
**Port:** 5007  
**Database:** CapacityDB

**Purpose:** Manage work centers, resources, and capacity allocations.

**Key Entities:**
```
WorkCenter
├─ WorkCenterID (GUID)
├─ Code (string, unique)
├─ Description (string)
├─ Capacity (decimal, units/hour)
├─ Status (enum: Active|Inactive|Maintenance)
├─ CreatedAt (DateTime)
└─ UpdatedAt (DateTime)

Resource
├─ ResourceID (GUID)
├─ ResourceType (enum: Labor|Equipment|Tool)
├─ Name (string)
├─ WorkCenterID (GUID, FK)
├─ Capacity (decimal)
├─ Status (enum: Active|Inactive)
└─ CreatedAt (DateTime)

ResourceAllocation
├─ AllocationID (GUID)
├─ ResourceID (GUID, FK)
├─ WOID (GUID, FK WorkOrder)
├─ AllocationStart (DateTime)
├─ AllocationEnd (DateTime)
├─ AllocatedQuantity (decimal)
├─ Status (enum: Planned|Allocated|InUse|Released)
└─ CreatedAt (DateTime)

Shift
├─ ShiftID (GUID)
├─ Name (string: Morning|Afternoon|Night|Custom)
├─ StartTime (TimeSpan)
├─ EndTime (TimeSpan)
├─ Capacity (decimal)
└─ IsActive (bool)
```

**Key Controllers & Endpoints:**

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/CapacityPlanning/work-centers` | GET | List work centers |
| `/CapacityPlanning/work-centers` | POST | Create work center |
| `/CapacityPlanning/work-centers/{id}` | PUT | Update work center |
| `/CapacityPlanning/resource-allocations` | GET | List allocations |
| `/CapacityPlanning/resource-allocations` | POST | Create allocation |

---

### 3.8 Quality Management Module
**Port:** 5008  
**Database:** QualityDB

**Purpose:** Manage inspection plans, quality results, and non-conformances.

**Key Entities:**
```
InspectionPlan
├─ PlanID (GUID)
├─ ProductID (GUID, FK)
├─ PlanType (enum: ReceivingInspection|InProcessInspection|FinalInspection)
├─ Frequency (enum: EveryLot|Sample|Statistical)
├─ SampleSize (int, nullable)
├─ PassCriteria (JSON)
├─ Status (enum: Active|Inactive|Archived)
├─ CreatedAt (DateTime)
└─ UpdatedAt (DateTime)

InspectionResult
├─ ResultID (GUID)
├─ PlanID (GUID, FK)
├─ LotID (GUID, FK)
├─ InspectionDate (DateTime)
├─ Inspector (GUID, FK User)
├─ ItemsInspected (int)
├─ ItemsPass (int)
├─ ItemsFail (int)
├─ Result (enum: Pass|Fail|Conditional)
└─ Notes (string)

NonConformance
├─ NCID (GUID)
├─ ResultID (GUID, FK)
├─ ProductID (GUID, FK)
├─ Description (string)
├─ Severity (enum: Minor|Major|Critical)
├─ RootCause (string, nullable)
├─ CorrectiveAction (string, nullable)
├─ Status (enum: Open|InProgress|Resolved|Closed)
├─ CreatedBy (GUID, FK User)
├─ CreatedAt (DateTime)
└─ DueDate (DateTime)

QualityMetrics
├─ MetricID (GUID)
├─ PeriodStart (DateTime)
├─ PeriodEnd (DateTime)
├─ DefectRate (decimal, %)
├─ FYield (decimal, %)
├─ CpK (decimal)
└─ Trends (JSON)
```

**Key Controllers & Endpoints:**

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/api/quality/inspection-plans` | GET | List inspection plans |
| `/api/quality/inspection-plans` | POST | Create plan |
| `/api/quality/inspection-results` | GET | List results |
| `/api/quality/inspection-results` | POST | Create result |
| `/api/quality/non-conformances` | GET | List NCs |
| `/api/quality/non-conformances` | POST | Create NC |

---

### 3.9 Costing Module (CSFR)
**Port:** 5009  
**Database:** CostDB

**Purpose:** Track production costs, cost centers, and scrap records.

**Key Entities:**
```
CostCenter
├─ CostCenterID (GUID)
├─ Code (string, unique)
├─ Description (string)
├─ Department (string)
├─ BudgetAmount (decimal)
├─ YearMonth (string: "2024-06")
└─ Status (enum: Active|Closed)

ProductionCost
├─ CostID (GUID)
├─ WOID (GUID, FK)
├─ CostCenterID (GUID, FK)
├─ MaterialCost (decimal)
├─ LaborCost (decimal)
├─ OverheadCost (decimal)
├─ TotalCost (decimal)
├─ CostPerUnit (decimal)
├─ ActualCost (decimal, nullable)
├─ Variance (decimal, nullable)
└─ RecordedDate (DateTime)

ScrapRecord
├─ ScrapID (GUID)
├─ WOID (GUID, FK)
├─ ProductID (GUID, FK)
├─ Quantity (decimal)
├─ Reason (string)
├─ Cost (decimal)
├─ RecordedBy (GUID, FK User)
├─ RecordedDate (DateTime)
└─ Notes (string)
```

**Key Controllers & Endpoints:**

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/api/costing/cost-centers` | GET | List cost centers |
| `/api/costing/production-costs` | GET | List costs |
| `/api/costing/production-costs` | POST | Record cost |
| `/api/costing/scrap-records` | GET | List scrap records |
| `/api/costing/scrap-records` | POST | Record scrap |

---

### 3.10 Reporting & KPI Module
**Port:** 5010  
**Database:** ReportDB

**Purpose:** Generate reports, track KPIs, and maintain audit packages.

**Key Entities:**
```
Report
├─ ReportID (GUID)
├─ Name (string)
├─ Description (string)
├─ ReportType (enum: Production|Quality|Financial|Inventory|Custom)
├─ Filters (JSON)
├─ CreatedBy (GUID, FK User)
├─ CreatedAt (DateTime)
├─ Schedule (string, cron, nullable)
└─ IsPublished (bool)

KPI
├─ KPIID (GUID)
├─ Name (string)
├─ Category (enum: Production|Quality|Efficiency|Cost|Safety)
├─ Formula (string, calculation logic)
├─ TargetValue (decimal)
├─ ActualValue (decimal)
├─ Frequency (enum: Daily|Weekly|Monthly|Quarterly|Annually)
├─ LastCalculated (DateTime)
└─ Status (enum: OnTrack|AtRisk|Off|NotApplicable)

AuditPackage
├─ PackageID (GUID)
├─ Description (string)
├─ PeriodStart (DateTime)
├─ PeriodEnd (DateTime)
├─ CreatedBy (GUID, FK User)
├─ CreatedAt (DateTime)
├─ Data (JSON, aggregated audit data)
└─ Status (enum: Draft|Finalized|Archived)
```

**Key Controllers & Endpoints:**

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/api/reporting/reports` | GET | List reports |
| `/api/reporting/reports` | POST | Create report |
| `/api/reporting/kpis` | GET | List KPIs |
| `/api/reporting/audit-packages` | GET | List audit packages |
| `/api/reporting/audit-packages` | POST | Create audit package |

---

### 3.11 Notifications & Tasks Module
**Port:** 5011  
**Database:** NotificationDB

**Purpose:** Manage notifications, tasks, and messaging.

**Note:** This module is **NOT** in the `run-all-services.ps1` startup script. Frontend will need mock data or manual service startup.

---

## 4. API Gateway & Routing

### Gateway Configuration (Port 5000)

The **Ocelot API Gateway** aggregates all microservices and provides:
- **Request routing** to appropriate microservices
- **JWT validation** for all protected endpoints
- **CORS support** for frontend on localhost:4200
- **Swagger aggregation** at `/swagger/docs`

### Gateway Routes Summary

| Frontend Path | Upstream Route | Backend Service | Port |
|---|---|---|---|
| `/manuplan/iam/*` | `/IAM/*` | IAM Module | 5001 |
| `/manuplan/iam/auth/*` | `/IAM/auth/*` | IAM Module (Public) | 5001 |
| `/manuplan/products/*` | `/api/products/*` | Product BOM | 5002 |
| `/manuplan/boms/*` | `/api/boms/*` | Product BOM | 5002 |
| `/manuplan/routings/*` | `/api/routings/*` | Product BOM | 5002 |
| `/manuplan/planning/*` | `/Planning/*` | MPS & MRP | 5003 |
| `/manuplan/workexecution/*` | `/WorkExecution/*` | Work Execution | 5004 |
| `/manuplan/inventory/*` | `/api/v1/inventory/*` | Inventory | 5005 |
| `/api/v1/stock-alerts/*` | `/api/v1/stock-alerts/*` | Inventory | 5005 |
| `/api/v1/lot-thresholds/*` | `/api/v1/lot-thresholds/*` | Inventory | 5005 |
| `/manuplan/maintenance/*` | `/api/v1/maintenance/*` | Maintenance | 5006 |
| `/manuplan/capacity/*` | `/CapacityPlanning/*` | Capacity Planning | 5007 |
| `/manuplan/quality/*` | `/api/quality/*` | Quality Management | 5008 |
| `/manuplan/costing/*` | `/api/costing/*` | CSFR/Costing | 5009 |
| `/manuplan/reporting/*` | `/api/reporting/*` | Reporting & KPI | 5010 |
| `/manuplan/tasks/*` | `/api/tasks/*` | Notifications & Tasks | 5011 |
| `/manuplan/notifications/*` | `/api/notifications/*` | Notifications & Tasks | 5011 |

---

## 5. Authentication & Authorization

### JWT Token Structure

**Header:**
```json
{
  "alg": "HS256",
  "typ": "JWT"
}
```

**Payload:**
```json
{
  "sub": "user-guid",
  "email": "user@company.com",
  "role": "Planner",
  "iat": 1717000000,
  "exp": 1717003600,
  "iss": "ManuPlan.IAM",
  "aud": "ManuPlan"
}
```

**Signature:** HMAC-SHA256 with key: `ManuPlanSuperSecretKey12345678901234`

### Authentication Flow

```
1. Frontend POST /manuplan/iam/auth/login
   └─ Body: { email, password }
   └─ Response: { success: true, data: { token: "eyJ..." }, message: "Login successful" }

2. Frontend stores token in localStorage/sessionStorage

3. All subsequent requests
   └─ Header: Authorization: Bearer eyJ...

4. Gateway validates JWT
   └─ Checks signature
   └─ Validates issuer, audience, expiry
   └─ Extracts claims (userId, email, role)

5. Token expires after 60 minutes
   └─ ⚠️ NO refresh token mechanism
   └─ User must login again
```

### Authorization

Role-based access control (RBAC) with 10 roles:
- **Admin** - Full system access
- **Planner** - Production planning, MPS/MRP
- **Supervisor** - Work order oversight
- **Operator** - Work execution, logging
- **Quality** - Inspection, quality checks
- **Material** - Inventory management
- **Buyer** - Purchasing, sourcing
- **Finance** - Cost tracking
- **Auditor** - Audit logging, compliance
- **Maintenance** - Maintenance management

**⚠️ Known Gap:** Role-based endpoint authorization not fully implemented. Frontend must handle role-based UI visibility.

---

## 6. Database Schema Overview

### Database Instances

**IAMDB**
- Host: `LTIN666784\SQLEXPRESS`
- Databases: User, AuditLog, Role

**All Other Services**
- Host: `LTIN689235\SQLEXPRESS`
- Individual databases per service

### Entity Relationships

```
User (IAMDB)
  ├─ 1:N → AuditLog (same DB)
  └─ 1:N → Created/Modified records (Foreign Key references in other DBs)

Product (ProductBOMDB)
  ├─ 1:N → BOM
  ├─ 1:N → Routing
  ├─ 1:N → Stock (FK in InventoryDB)
  ├─ 1:N → WorkOrder (FK in WorkExecutionDB)
  └─ 1:N → InspectionPlan (FK in QualityDB)

WorkOrder (WorkExecutionDB)
  ├─ 1:N → WorkOperation
  └─ 1:N → ProductionLog

WorkCenter (CapacityDB)
  ├─ 1:N → RoutingOperation (FK reference from ProductBOMDB)
  └─ 1:N → ResourceAllocation (FK from WorkExecutionDB)

Lot (InventoryDB)
  ├─ 1:N → StockMovement
  └─ 1:N → InspectionResult (FK to QualityDB)
```

---

## 7. API Endpoints Reference

### Quick Reference by Service

#### IAM Service (Port 5001)
```
POST   /IAM/auth/login                    # Public, login
POST   /IAM/auth/logout                   # Protected, logout
POST   /IAM/auth/verify-otp               # Public, OTP verification
GET    /IAM/users/all                     # Protected, list users
GET    /IAM/users/details/{id}            # Protected, user details
POST   /IAM/users/post                    # Protected, create user
PUT    /IAM/users/update/{id}             # Protected, update user
DELETE /IAM/users/delete/{id}             # Protected, delete user
GET    /IAM/audit-logs                    # Protected, list audit logs
```

#### Product & BOM Service (Port 5002)
```
GET    /api/products                      # Protected, list products
POST   /api/products                      # Protected, create product
GET    /api/products/{id}                 # Protected, product details
PUT    /api/products/{id}                 # Protected, update product
DELETE /api/products/{id}                 # Protected, delete product
GET    /api/boms                          # Protected, list BOMs
POST   /api/boms                          # Protected, create BOM
GET    /api/boms/{id}                     # Protected, BOM details
PUT    /api/boms/{id}                     # Protected, update BOM
DELETE /api/boms/{id}                     # Protected, delete BOM
GET    /api/routings                      # Protected, list routings
POST   /api/routings                      # Protected, create routing
GET    /api/routings/{id}                 # Protected, routing details
PUT    /api/routings/{id}                 # Protected, update routing
DELETE /api/routings/{id}                 # Protected, delete routing
```

#### Planning Service (Port 5003)
```
GET    /Planning/mps                      # Protected, list MPS runs
POST   /Planning/mps                      # Protected, create MPS
GET    /Planning/mps/{id}                 # Protected, MPS details
POST   /Planning/mps/{id}/run             # Protected, execute MPS
GET    /Planning/mrp                      # Protected, list MRP runs
POST   /Planning/mrp                      # Protected, create MRP
POST   /Planning/mrp/{id}/execute         # Protected, execute MRP
GET    /Planning/planned-orders           # Protected, list planned orders
```

#### Work Execution Service (Port 5004)
```
GET    /WorkExecution/work-orders         # Protected, list work orders
POST   /WorkExecution/work-orders         # Protected, create work order
GET    /WorkExecution/work-orders/{id}    # Protected, WO details
PUT    /WorkExecution/work-orders/{id}    # Protected, update work order
GET    /WorkExecution/work-operations     # Protected, list operations
POST   /WorkExecution/work-operations     # Protected, create operation
PUT    /WorkExecution/work-operations/{id}# Protected, update operation
POST   /WorkExecution/production-logs     # Protected, log production
GET    /WorkExecution/metrics             # Protected, get metrics
```

#### Inventory Service (Port 5005)
```
GET    /api/v1/inventory/stock            # Protected, list stock
POST   /api/v1/inventory/stock            # Protected, create stock
GET    /api/v1/inventory/stock/{id}       # Protected, stock details
PUT    /api/v1/inventory/stock/{id}       # Protected, update stock
GET    /api/v1/inventory/movements        # Protected, list movements
POST   /api/v1/inventory/movements        # Protected, create movement
GET    /api/v1/stock-alerts               # Protected, stock alerts
GET    /api/v1/lot-thresholds             # Protected, lot thresholds
GET    /api/v1/inventory/cycle-counts     # Protected, cycle counts
POST   /api/v1/inventory/cycle-counts     # Protected, create cycle count
```

#### Maintenance Service (Port 5006)
```
GET    /api/v1/maintenance/plans          # Protected, list plans
POST   /api/v1/maintenance/plans          # Protected, create plan
GET    /api/v1/maintenance/plans/{id}     # Protected, plan details
PUT    /api/v1/maintenance/plans/{id}     # Protected, update plan
GET    /api/v1/maintenance/work-orders    # Protected, list WOs
POST   /api/v1/maintenance/work-orders    # Protected, create WO
GET    /api/v1/maintenance/requests       # Protected, list requests
POST   /api/v1/maintenance/requests       # Protected, create request
```

#### Capacity Planning Service (Port 5007)
```
GET    /CapacityPlanning/work-centers     # Protected, list work centers
POST   /CapacityPlanning/work-centers     # Protected, create work center
GET    /CapacityPlanning/work-centers/{id}# Protected, work center details
PUT    /CapacityPlanning/work-centers/{id}# Protected, update work center
GET    /CapacityPlanning/resource-allocations      # Protected, list allocations
POST   /CapacityPlanning/resource-allocations      # Protected, create allocation
GET    /CapacityPlanning/resource-allocations/{id} # Protected, allocation details
```

#### Quality Management Service (Port 5008)
```
GET    /api/quality/inspection-plans      # Protected, list plans
POST   /api/quality/inspection-plans      # Protected, create plan
GET    /api/quality/inspection-plans/{id} # Protected, plan details
PUT    /api/quality/inspection-plans/{id} # Protected, update plan
GET    /api/quality/inspection-results    # Protected, list results
POST   /api/quality/inspection-results    # Protected, create result
PUT    /api/quality/inspection-results/{id}# Protected, update result
GET    /api/quality/non-conformances      # Protected, list NCs
POST   /api/quality/non-conformances      # Protected, create NC
PUT    /api/quality/non-conformances/{id} # Protected, update NC
```

#### Costing Service (Port 5009)
```
GET    /api/costing/cost-centers          # Protected, list cost centers
POST   /api/costing/cost-centers          # Protected, create cost center
GET    /api/costing/production-costs      # Protected, list costs
POST   /api/costing/production-costs      # Protected, record cost
GET    /api/costing/scrap-records         # Protected, list scrap
POST   /api/costing/scrap-records         # Protected, record scrap
```

#### Reporting Service (Port 5010)
```
GET    /api/reporting/reports             # Protected, list reports
POST   /api/reporting/reports             # Protected, create report
GET    /api/reporting/reports/{id}        # Protected, report details
GET    /api/reporting/kpis                # Protected, list KPIs
POST   /api/reporting/kpis                # Protected, create KPI
GET    /api/reporting/audit-packages      # Protected, list packages
POST   /api/reporting/audit-packages      # Protected, create package
```

#### Notifications Service (Port 5011)
```
GET    /api/notifications                 # Protected, list notifications
POST   /api/notifications                 # Protected, create notification
GET    /api/tasks                         # Protected, list tasks
POST   /api/tasks                         # Protected, create task
```

---

## 8. Frontend Architecture

### Technology Stack (To Be Finalized)

**Framework:** Angular 18 or React 18  
**State Management:** NgRx or Redux  
**UI Library:** Angular Material or Material UI  
**Styling:** CSS/SCSS with Design System Tokens  
**Charts:** NgApex / Recharts  
**Forms:** Reactive Forms / React Hook Form  
**HTTP Client:** HttpClientModule / Axios  
**Testing:** Jasmine/Karma or Jest / React Testing Library

### Frontend Project Structure (Planned)

```
manuplan-frontend/
├── src/
│   ├── app/
│   │   ├── core/                    # Core services, guards, interceptors
│   │   │   ├── guards/
│   │   │   │   ├── auth.guard.ts
│   │   │   │   └── role.guard.ts
│   │   │   ├── interceptors/
│   │   │   │   └── jwt.interceptor.ts
│   │   │   ├── services/
│   │   │   │   ├── auth.service.ts
│   │   │   │   ├── api.service.ts
│   │   │   │   └── notification.service.ts
│   │   │   └── models/
│   │   │       ├── auth.model.ts
│   │   │       ├── user.model.ts
│   │   │       └── api-response.model.ts
│   │   │
│   │   ├── shared/                  # Shared components, pipes, directives
│   │   │   ├── components/
│   │   │   │   ├── header/
│   │   │   │   ├── sidebar/
│   │   │   │   ├── footer/
│   │   │   │   └── dialogs/
│   │   │   ├── pipes/
│   │   │   ├── directives/
│   │   │   └── constants/
│   │   │
│   │   ├── modules/                 # Feature modules
│   │   │   ├── auth/
│   │   │   │   ├── login/
│   │   │   │   ├── auth.service.ts
│   │   │   │   └── auth.module.ts
│   │   │   │
│   │   │   ├── dashboard/
│   │   │   │   ├── admin-dashboard/
│   │   │   │   ├── operator-dashboard/
│   │   │   │   └── dashboard.module.ts
│   │   │   │
│   │   │   ├── production/          # Production Planning & Execution
│   │   │   │   ├── work-orders/
│   │   │   │   │   ├── work-order-list/
│   │   │   │   │   ├── work-order-detail/
│   │   │   │   │   ├── work-order-create/
│   │   │   │   │   └── work-order.service.ts
│   │   │   │   ├── work-operations/
│   │   │   │   ├── production-logs/
│   │   │   │   └── production.module.ts
│   │   │   │
│   │   │   ├── planning/            # MPS & MRP
│   │   │   │   ├── mps/
│   │   │   │   ├── mrp/
│   │   │   │   ├── planned-orders/
│   │   │   │   └── planning.module.ts
│   │   │   │
│   │   │   ├── product/             # Products, BOMs, Routings
│   │   │   │   ├── products/
│   │   │   │   ├── boms/
│   │   │   │   ├── routings/
│   │   │   │   └── product.module.ts
│   │   │   │
│   │   │   ├── inventory/           # Inventory Management
│   │   │   │   ├── stock/
│   │   │   │   ├── movements/
│   │   │   │   ├── cycle-counts/
│   │   │   │   └── inventory.module.ts
│   │   │   │
│   │   │   ├── quality/             # Quality Management
│   │   │   │   ├── inspection-plans/
│   │   │   │   ├── inspection-results/
│   │   │   │   ├── non-conformances/
│   │   │   │   └── quality.module.ts
│   │   │   │
│   │   │   ├── maintenance/         # Maintenance Management
│   │   │   │   ├── maintenance-plans/
│   │   │   │   ├── maintenance-work-orders/
│   │   │   │   └── maintenance.module.ts
│   │   │   │
│   │   │   ├── capacity/            # Capacity Planning
│   │   │   │   ├── work-centers/
│   │   │   │   ├── resource-allocations/
│   │   │   │   └── capacity.module.ts
│   │   │   │
│   │   │   ├── reporting/           # Reports & KPIs
│   │   │   │   ├── reports/
│   │   │   │   ├── kpis/
│   │   │   │   ├── audit-packages/
│   │   │   │   └── reporting.module.ts
│   │   │   │
│   │   │   ├── admin/               # Admin Dashboard
│   │   │   │   ├── users/
│   │   │   │   ├── roles/
│   │   │   │   ├── audit-logs/
│   │   │   │   ├── system-health/
│   │   │   │   └── admin.module.ts
│   │   │   │
│   │   │   └── accounts/            # Account Management
│   │   │       ├── profile/
│   │   │       ├── settings/
│   │   │       └── accounts.module.ts
│   │   │
│   │   ├── store/                   # NgRx State Management (if using NgRx)
│   │   │   ├── app.state.ts
│   │   │   ├── auth/
│   │   │   ├── users/
│   │   │   └── products/
│   │   │
│   │   ├── app.component.ts
│   │   ├── app.module.ts
│   │   └── app-routing.module.ts
│   │
│   ├── assets/                      # Static files
│   │   ├── images/
│   │   ├── icons/
│   │   └── styles/
│   │
│   ├── styles/                      # Global styles
│   │   ├── design-tokens.scss
│   │   ├── typography.scss
│   │   ├── colors.scss
│   │   ├── spacing.scss
│   │   ├── animations.scss
│   │   └── global.scss
│   │
│   ├── environments/
│   │   ├── environment.ts
│   │   └── environment.prod.ts
│   │
│   ├── main.ts
│   └── index.html
│
├── angular.json / next.config.js
├── tsconfig.json
├── package.json
└── README.md
```

### Key Frontend Features

#### 1. Authentication Module
- Login page with email/password
- SSO button (placeholder, not yet implemented)
- Role-based access control
- JWT token management
- Session timeout handling

#### 2. Dashboard Module
- **Admin Dashboard**
  - System health overview (mock data)
  - User activity logs
  - KPI summary
  - Recent audit logs
  
- **Operator Dashboard**
  - Active work orders
  - Production logs quick entry
  - Daily metrics
  
- **Planner Dashboard**
  - MPS/MRP status
  - Planned vs actual production
  - Resource utilization

#### 3. Production Module
- Work Order Management
  - Create, update, release work orders
  - Track status (Draft → Released → InProgress → Completed)
  - View associated operations
  - Production logging interface

#### 4. Planning Module
- MPS (Master Production Schedule)
  - Define demand
  - Generate MPS
  - Execute MPS runs
  
- MRP (Material Requirements Planning)
  - Execute MRP based on MPS
  - View planned orders
  - Material requirements by date

#### 5. Product Management
- Product catalog with SKU, description, UOM, type, status
- Bill of Materials (BOM) management
  - Define BOM lines
  - Manage versions
  - Track effective dates
  
- Routing management
  - Define operations sequence
  - Set setup/run times
  - Link to work centers

#### 6. Inventory Management
- Stock tracking
  - On-hand quantities
  - Reserved quantities
  - Locations
  
- Stock movements
  - Receipts, consumption, transfers
  - Lot tracking
  - Traceability

- Cycle counts and reconciliation

#### 7. Quality Management
- Inspection plans
- Inspection results recording
- Non-conformance tracking
- Quality metrics dashboard

#### 8. Maintenance
- Maintenance plans (preventive, predictive, corrective)
- Maintenance work order tracking
- Maintenance requests

#### 9. Capacity Planning
- Work center management
- Resource allocation
- Shift management
- Capacity utilization charts

#### 10. Reporting & Analytics
- Custom reports
- KPI dashboards
- Real-time metrics
- Audit trail access

#### 11. Admin Panel
- User management
- Role & permission management
- Audit log viewer
- System configuration (if needed)

### Design System (Frozen)

The frontend uses a frozen design system from Build Spec v1.0 §3:

**Colors:**
- Primary: #2E5090 (Deep Blue)
- Secondary: #1E88E5 (Bright Blue)
- Success: #43A047 (Green)
- Warning: #FB8C00 (Orange)
- Error: #E53935 (Red)
- Neutral: #757575 (Gray)

**Typography:**
- Headings: Roboto 700 (Bold)
- Body: Roboto 400 (Regular)
- Small: Roboto 300 (Light)

**Spacing:**
- Base: 8px (multiples: 8, 16, 24, 32, 40, 48px)

**Components:**
- Buttons, Input fields, Dropdowns, Tables, Cards, Modals, Notifications

---

## 9. Development Setup

### Backend Setup

#### Prerequisites
- .NET 8 SDK
- SQL Server 2019+ (with two instances: LTIN666784 and LTIN689235)
- Visual Studio 2022 or VS Code

#### Step 1: Database Setup
```sql
-- On LTIN666784\SQLEXPRESS
CREATE DATABASE IAMDB;

-- On LTIN689235\SQLEXPRESS
CREATE DATABASE ProductBOMDB;
CREATE DATABASE PlanningDB;
CREATE DATABASE WorkExecutionDB;
CREATE DATABASE InventoryDB;
CREATE DATABASE MaintenanceDB;
CREATE DATABASE CapacityDB;
CREATE DATABASE QualityDB;
CREATE DATABASE CostDB;
CREATE DATABASE ReportDB;
CREATE DATABASE NotificationDB;
```

#### Step 2: Run Migrations (if using Entity Framework Migrations)
```powershell
cd ManuplanBackend
dotnet ef database update --project ManuPlan.IAMM
dotnet ef database update --project ManuPlan.ProductBOM
# ... repeat for all services
```

#### Step 3: Start All Services
```powershell
cd ManuplanBackend
.\run-all-services.ps1
```

This will start:
- Gateway on port 5000
- IAM on port 5001
- ProductBOM on port 5002
- Planning on port 5003
- WorkExecution on port 5004
- Inventory on port 5005
- Maintenance on port 5006
- CapacityPlanning on port 5007
- Quality on port 5008
- CSFR/Costing on port 5009
- ReportAndKPI on port 5010

**⚠️ Note:** Services 9 (Costing) and 10 (Reporting) are NOT in the startup script. Start them manually:
```powershell
dotnet run --project ManuPlan.CSFR
dotnet run --project ManuPlan.ReportAndKPI
```

#### Verify Backend
- Gateway: http://localhost:5000/swagger/docs
- Each service has individual Swagger docs accessible via gateway

### Frontend Setup

#### Prerequisites
- Node.js 18+ with npm
- Angular CLI or Create React App
- VS Code or similar IDE

#### Step 1: Clone Frontend Repository
```bash
git clone https://github.com/ManuPlan-Project/ManuPlan-Frontend.git
cd ManuPlan-Frontend
```

#### Step 2: Install Dependencies
```bash
npm install
```

#### Step 3: Configure API Base URL
Edit `src/environments/environment.ts`:
```typescript
export const environment = {
  production: false,
  apiBaseUrl: 'http://localhost:5000'
};
```

#### Step 4: Start Development Server
```bash
ng serve
// or
npm start
```

Frontend will be available at http://localhost:4200

#### Step 5: Test Login
- Navigate to http://localhost:4200/login
- Use test credentials (ask team lead)
- Verify JWT token is stored

---

## 10. Known Gaps & Limitations

### Backend Gaps (Frozen - No Changes Planned)

| Gap | Impact | Workaround |
|---|---|---|
| **No SSO endpoint** | Login page has SSO button but no backend | Frontend: Hide SSO button or mock |
| **No MFA flow** | User.MFAEnabled field exists but unused | Frontend: Skip MFA in login flow |
| **No refresh token** | Token expires in 60 min | Frontend: Force re-login when token expires |
| **No health check endpoint** | Admin dashboard can't check service health | Frontend: Mock system health data |
| **No Notification/Task entities** | Services exist but entities not defined | Frontend: Mock notification data |
| **Missing services in startup** | CSFR & ReportAndKPI not auto-starting | Manual startup or update script |
| **Database host mismatch** | IAMDB on different host than others | Connection strings already configured |

### Frontend Gaps (To Be Implemented)

- [ ] Comprehensive error handling & user feedback
- [ ] Form validation on all input screens
- [ ] Pagination for large data lists
- [ ] Search & filter functionality
- [ ] Export to Excel/PDF for reports
- [ ] Real-time notifications (WebSocket)
- [ ] Audit log export
- [ ] Mobile responsiveness
- [ ] Dark mode theme
- [ ] Multi-language support (i18n)
- [ ] Accessibility (WCAG 2.1)

---

## 11. Team Roles & Responsibilities

| Role | Person | Modules | Status |
|---|---|---|---|
| **IAM & ProductBOM Backend** | Divyansh Saxena | IAM, ProductBOM | ✅ Complete |
| **Phase 1 Backend Foundation** | Divyansh Saxena | Planning, WorkExecution | ✅ Complete |
| **Admin Dashboard Frontend** | TBD | Users, Roles, System Config | 🔄 In Progress |
| **Production Execution** | TBD | Work Orders, Production Logs | 🔄 In Progress |
| **Planning Module** | TBD | MPS, MRP, Planned Orders | ⏳ Pending |
| **Inventory Management** | TBD | Stock, Movements, Cycle Counts | ⏳ Pending |
| **Quality Management** | TBD | Inspection, Non-conformances | ⏳ Pending |
| **Reporting & Analytics** | TBD | Reports, KPIs, Dashboards | ⏳ Pending |

---

## 12. Deployment

### Development Environment
- Backend: Visual Studio debug / dotnet run
- Frontend: npm start / ng serve

### Staging Environment
- Backend: Docker containers or IIS
- Frontend: Static hosting on nginx / IIS

### Production Environment
- Backend: Kubernetes or Docker Swarm
- Frontend: CDN + Static hosting
- Database: SQL Server Enterprise with HA/DR

---

## 13. Appendix

### Useful Commands

**Backend:**
```powershell
# Start all services
cd ManuplanBackend
.\run-all-services.ps1

# Build solution
dotnet build

# Run tests
dotnet test

# Create migration
dotnet ef migrations add MigrationName --project ManuPlan.IAMM

# Update database
dotnet ef database update --project ManuPlan.IAMM
```

**Frontend:**
```bash
# Install dependencies
npm install

# Start dev server
npm start

# Build for production
npm run build

# Run tests
npm test

# Run linter
npm run lint
```

### Default Test User Credentials

```
Email: admin@manuplan.com
Password: ManuPlan@123456
Role: Admin
```

*(Ask team lead for additional test accounts)*

### API Testing

**Swagger UI (All Services Aggregated):**
- http://localhost:5000/swagger/docs

**Individual Service Swagger:**
- IAM: http://localhost:5001/swagger/ui/index.html
- ProductBOM: http://localhost:5002/swagger/ui/index.html
- etc.

**Postman Collection:**
- [Download from GitHub](https://github.com/ManuPlan-Project/ManuPlan-WebApi-Backend)

---

**Document Version:** 1.0  
**Last Updated:** June 2026  
**Owner:** Divyansh Saxena  
**Status:** Final - Ready for Team Review

---
