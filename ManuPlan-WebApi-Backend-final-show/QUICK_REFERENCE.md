# ManuPlan - Quick Reference Guide

## 🎯 At a Glance

| Item | Details |
|------|---------|
| **Project** | ManuPlan - Manufacturing Planning & Execution System |
| **Owner** | Divyansh Saxena |
| **Backend** | .NET 8 Microservices (11 services) |
| **Frontend** | Angular/React (Port 4200) - Separate repository |
| **API Gateway** | Ocelot (Port 5000) |
| **Database** | SQL Server (2 instances) |
| **Status** | Backend: ✅ Frozen | Frontend: 🔄 In Development |

---

## 📡 Service Ports & URLs

```
Gateway:              http://localhost:5000
Frontend:             http://localhost:4200

Microservices:
├─ IAM                http://localhost:5001
├─ ProductBOM         http://localhost:5002
├─ Planning           http://localhost:5003
├─ WorkExecution      http://localhost:5004
├─ Inventory          http://localhost:5005
├─ Maintenance        http://localhost:5006
├─ CapacityPlanning   http://localhost:5007
├─ Quality            http://localhost:5008
├─ Costing (CSFR)     http://localhost:5009
├─ Reporting & KPI    http://localhost:5010
└─ Notifications      http://localhost:5011

Swagger Docs:
├─ All services       http://localhost:5000/swagger/docs
├─ Individual         http://localhost:{port}/swagger/ui/index.html
```

---

## 🚀 Quick Start

### Start Backend
```powershell
cd ManuplanBackend
.\run-all-services.ps1
```

### Start Frontend
```bash
npm install
npm start
```

### Test Login
- URL: http://localhost:4200/login
- Email: admin@manuplan.com
- Password: ManuPlan@123456
- Role: Admin

---

## 🔐 Authentication

### Login Flow
```bash
# POST /manuplan/iam/auth/login
{
  "email": "admin@manuplan.com",
  "password": "ManuPlan@123456"
}

# Response
{
  "success": true,
  "data": {
    "token": "eyJ0eXAiOiJKV1QiLCJhbGc..."
  },
  "message": "Login successful"
}
```

### Use Token
```bash
Authorization: Bearer eyJ0eXAiOiJKV1QiLCJhbGc...
```

### Token Details
- **Expires:** 60 minutes
- **Algorithm:** HMAC-SHA256
- **Key:** `ManuPlanSuperSecretKey12345678901234`
- **Issuer:** `ManuPlan.IAM`
- **Audience:** `ManuPlan`

---

## 📊 User Roles (10 Total)

| Role | Modules | Permissions |
|------|---------|-------------|
| **Admin** | All | Full access |
| **Planner** | Planning, MPS/MRP | Create plans, run MRP |
| **Supervisor** | Production | Manage work orders |
| **Operator** | Production | Log production |
| **Quality** | Quality | Inspection, NC |
| **Material** | Inventory | Stock management |
| **Buyer** | Purchasing | Orders, sourcing |
| **Finance** | Costing | Cost tracking |
| **Auditor** | Reporting | Audit logs |
| **Maintenance** | Maintenance | Maintenance tasks |

---

## 📁 Key Entities & Models

### User
```
UserId (GUID) | Name | Email | Role | PasswordHash | MFAEnabled | Status
```

### Product
```
ProductID | SKU | Title | Description | UnitOfMeasure | ProductType | Status
```

### WorkOrder
```
WOID | ProductID | BOMVersion | RoutingVersion | QtyPlanned | QtyCompleted
StartDate | DueDate | Status (Draft→Released→InProgress→Completed→Closed)
```

### WorkOperation
```
WorkOperationID | WOID | OperationNumber | WorkCenterID
PlannedStartDate | PlannedEndDate | ActualStartDate | ActualEndDate
Status (Planned→Ready→InProgress→Completed→OnHold)
```

### BOM (Bill of Materials)
```
BOMID | ProductID | Version | LinesJSON | EffectiveFrom | Status
LinesJSON = [{ComponentProductID, Quantity, ScrapPercentage, Notes}, ...]
```

### Inventory Stock
```
StockID | ProductID | LocationID | QuantityOnHand | QuantityReserved
QuantityAvailable | LastCountDate
```

### MaintenancePlan
```
PlanID | AssetID | PlanType (Preventive|Predictive|Corrective)
Frequency (Daily|Weekly|Monthly|Quarterly|Annually|OnCondition)
NextDueDate | Status
```

### InspectionPlan
```
PlanID | ProductID | PlanType (Receiving|InProcess|Final)
Frequency (EveryLot|Sample|Statistical) | PassCriteria (JSON) | Status
```

### NonConformance
```
NCID | ResultID | ProductID | Description
Severity (Minor|Major|Critical)
Status (Open→InProgress→Resolved→Closed)
```

---

## 🔌 API Endpoints by Service

### IAM (Port 5001)
```
POST   /manuplan/iam/auth/login           ← Public
POST   /manuplan/iam/auth/logout          ← Protected
POST   /manuplan/iam/auth/verify-otp      ← Public
GET    /manuplan/iam/users/all            ← Protected
GET    /manuplan/iam/users/details/{id}   ← Protected
POST   /manuplan/iam/users/post           ← Protected
PUT    /manuplan/iam/users/update/{id}    ← Protected
DELETE /manuplan/iam/users/delete/{id}    ← Protected
```

### ProductBOM (Port 5002)
```
GET    /manuplan/products                 ← Protected
POST   /manuplan/products                 ← Protected
PUT    /manuplan/products/{id}            ← Protected
DELETE /manuplan/products/{id}            ← Protected
GET    /manuplan/boms                     ← Protected
POST   /manuplan/boms                     ← Protected
PUT    /manuplan/boms/{id}                ← Protected
DELETE /manuplan/boms/{id}                ← Protected
GET    /manuplan/routings                 ← Protected
POST   /manuplan/routings                 ← Protected
PUT    /manuplan/routings/{id}            ← Protected
DELETE /manuplan/routings/{id}            ← Protected
```

### Planning (Port 5003)
```
GET    /manuplan/planning/mps             ← Protected
POST   /manuplan/planning/mps             ← Protected
POST   /manuplan/planning/mps/{id}/run    ← Protected
GET    /manuplan/planning/mrp             ← Protected
POST   /manuplan/planning/mrp             ← Protected
POST   /manuplan/planning/mrp/{id}/execute← Protected
GET    /manuplan/planning/planned-orders  ← Protected
```

### WorkExecution (Port 5004)
```
GET    /manuplan/workexecution/work-orders           ← Protected
POST   /manuplan/workexecution/work-orders           ← Protected
PUT    /manuplan/workexecution/work-orders/{id}      ← Protected
GET    /manuplan/workexecution/work-operations       ← Protected
POST   /manuplan/workexecution/work-operations       ← Protected
POST   /manuplan/workexecution/production-logs       ← Protected
GET    /manuplan/workexecution/metrics               ← Protected
```

### Inventory (Port 5005)
```
GET    /manuplan/inventory/stock                     ← Protected
POST   /manuplan/inventory/stock                     ← Protected
PUT    /manuplan/inventory/stock/{id}                ← Protected
GET    /manuplan/inventory/movements                 ← Protected
POST   /manuplan/inventory/movements                 ← Protected
GET    /api/v1/stock-alerts                          ← Protected
GET    /api/v1/lot-thresholds                        ← Protected
GET    /manuplan/inventory/cycle-counts              ← Protected
POST   /manuplan/inventory/cycle-counts              ← Protected
```

### Maintenance (Port 5006)
```
GET    /manuplan/maintenance/plans                   ← Protected
POST   /manuplan/maintenance/plans                   ← Protected
PUT    /manuplan/maintenance/plans/{id}              ← Protected
GET    /manuplan/maintenance/work-orders             ← Protected
POST   /manuplan/maintenance/work-orders             ← Protected
GET    /manuplan/maintenance/requests                ← Protected
POST   /manuplan/maintenance/requests                ← Protected
```

### Capacity Planning (Port 5007)
```
GET    /manuplan/capacity/work-centers               ← Protected
POST   /manuplan/capacity/work-centers               ← Protected
PUT    /manuplan/capacity/work-centers/{id}          ← Protected
GET    /manuplan/capacity/resource-allocations       ← Protected
POST   /manuplan/capacity/resource-allocations       ← Protected
PUT    /manuplan/capacity/resource-allocations/{id}  ← Protected
```

### Quality (Port 5008)
```
GET    /manuplan/quality/inspection-plans            ← Protected
POST   /manuplan/quality/inspection-plans            ← Protected
PUT    /manuplan/quality/inspection-plans/{id}       ← Protected
GET    /manuplan/quality/inspection-results          ← Protected
POST   /manuplan/quality/inspection-results          ← Protected
PUT    /manuplan/quality/inspection-results/{id}     ← Protected
GET    /manuplan/quality/non-conformances            ← Protected
POST   /manuplan/quality/non-conformances            ← Protected
PUT    /manuplan/quality/non-conformances/{id}       ← Protected
```

### Costing (Port 5009)
```
GET    /manuplan/costing/cost-centers                ← Protected
POST   /manuplan/costing/cost-centers                ← Protected
GET    /manuplan/costing/production-costs            ← Protected
POST   /manuplan/costing/production-costs            ← Protected
GET    /manuplan/costing/scrap-records               ← Protected
POST   /manuplan/costing/scrap-records               ← Protected
```

### Reporting (Port 5010)
```
GET    /manuplan/reporting/reports                   ← Protected
POST   /manuplan/reporting/reports                   ← Protected
GET    /manuplan/reporting/kpis                      ← Protected
POST   /manuplan/reporting/kpis                      ← Protected
GET    /manuplan/reporting/audit-packages            ← Protected
POST   /manuplan/reporting/audit-packages            ← Protected
```

### Notifications (Port 5011)
```
GET    /manuplan/notifications                       ← Protected
POST   /manuplan/notifications                       ← Protected
GET    /manuplan/tasks                               ← Protected
POST   /manuplan/tasks                               ← Protected
```

---

## 💾 Database Connections

### IAMDB (User Management)
```
Host:     LTIN666784\SQLEXPRESS
Database: IAMDB
Tables:   User, AuditLog, Role
```

### All Other Services
```
Host:     LTIN689235\SQLEXPRESS
Databases:
├─ ProductBOMDB
├─ PlanningDB
├─ WorkExecutionDB
├─ InventoryDB
├─ MaintenanceDB
├─ CapacityDB
├─ QualityDB
├─ CostDB
├─ ReportDB
└─ NotificationDB
```

---

## 🛠️ Development Commands

### Backend
```powershell
# Build solution
dotnet build

# Run tests
dotnet test

# Create migration
dotnet ef migrations add MigrationName --project ManuPlan.IAMM

# Update database
dotnet ef database update --project ManuPlan.IAMM

# Start specific service
dotnet run --project ManuPlan.Gateway
```

### Frontend
```bash
# Install dependencies
npm install

# Start development server
npm start

# Build for production
npm run build

# Run tests
npm test

# Run linter
npm run lint

# Generate component
ng generate component module-name/component-name
```

---

## ❌ Known Issues & Gaps

### Backend (FROZEN - Not Being Fixed)
- ❌ No SSO implementation (button exists, no backend)
- ❌ No MFA implementation (field exists, unused)
- ❌ No refresh token mechanism
- ❌ No system health endpoint
- ❌ No Notification/Task entity implementations
- ❌ CSFR & ReportAndKPI not in startup script
- ⚠️ Role-based endpoint authorization not enforced

### Frontend (To Be Implemented)
- ⬜ Error handling & user feedback
- ⬜ Form validation
- ⬜ Pagination for large lists
- ⬜ Search & filter functionality
- ⬜ Excel/PDF exports
- ⬜ Real-time notifications (WebSocket)
- ⬜ Mobile responsiveness
- ⬜ Dark mode theme
- ⬜ Multi-language support (i18n)
- ⬜ Accessibility (WCAG 2.1)

---

## 🔒 Security Checklist

- ✅ HTTPS required in production
- ✅ JWT token validation on all protected endpoints
- ✅ CORS restricted to localhost:4200
- ✅ SQL injection prevention (EF Core parameterized queries)
- ✅ Input validation on all endpoints
- ✅ Audit logging for all modifications
- ⏳ Rate limiting (future)
- ⏳ CSRF protection (future)
- ⏳ API key management (future)

---

## 📝 Response Format

### Success Response
```json
{
  "success": true,
  "data": { 
    "id": "550e8400-e29b-41d4-a716-446655440000",
    "name": "Sample Data"
  },
  "message": "Operation successful"
}
```

### Error Response
```json
{
  "success": false,
  "data": null,
  "message": "Invalid input provided",
  "errorCode": "VALIDATION_ERROR"
}
```

---

## 🧪 Testing

### Backend Testing
```powershell
# Run unit tests
dotnet test ManuPlan.IAMM.Tests

# Run with coverage
dotnet test /p:CollectCoverage=true

# Run specific test
dotnet test --filter Name~TestMethodName
```

### Frontend Testing
```bash
# Run unit tests
npm test

# Run with coverage
npm run test:coverage

# Run e2e tests
ng e2e

# Run tests in headless mode
npm run test:headless
```

---

## 📚 File Structure

```
ManuplanBackend/
├── ManuPlan.Gateway/               # API Gateway (Ocelot)
├── ManuPlan.IAMM/                  # Identity & Access Management
├── ManuPlan.ProductBOM/            # Products, BOMs, Routings
├── ManuPlan.MPSAndMRP/             # Master Production Schedule
├── ManuPlan.WorkExecution/         # Work Orders & Execution
├── Manuplan.Inventory/             # Inventory Management
├── Manuplan.Maintenance/           # Maintenance Management
├── ManuPlan.CapacityPlanning/      # Capacity & Resources
├── ManuPlan.QualityManagement/     # Quality & Inspection
├── ManuPlan.CSFR/                  # Costing & Finance
├── ManuPlan.ReportAndKPI/          # Reporting & Analytics
├── Manuplan.NotificationAndTask/   # Notifications & Tasks
├── ManuplanBackend.slnx            # Solution file
├── ocelot.json                     # Gateway routes
├── run-all-services.ps1            # Start all services
└── PROJECT_DOCUMENTATION.md        # (This file generated)
```

---

## 🚨 Troubleshooting

| Issue | Solution |
|-------|----------|
| **Services won't start** | Check SQL Server connection strings |
| **JWT validation fails** | Ensure token not expired (60 min), check secret key |
| **CORS error** | Verify frontend on localhost:4200, check gateway CORS policy |
| **Database not found** | Run migrations: `dotnet ef database update` |
| **Port already in use** | Check if service already running, kill process, restart |
| **401 Unauthorized** | Token missing or invalid, login again |
| **403 Forbidden** | User role doesn't have permission for endpoint |
| **404 Not Found** | Check API endpoint URL, ensure service is running |
| **500 Server Error** | Check service logs, database connection, business logic |

---

## 📞 Support & Contacts

| Role | Contact | Modules |
|------|---------|---------|
| **Backend Lead** | Divyansh Saxena | IAM, ProductBOM, Planning, Execution |
| **Frontend Lead** | TBD | All frontend modules |
| **Database Admin** | TBD | SQL Server maintenance |
| **DevOps Lead** | TBD | Deployment, infrastructure |

---

## 📅 Key Dates

- **Backend Complete:** June 2025
- **Phase 1 Frontend:** Q3 2026
- **Phase 2 Frontend:** Q4 2026
- **Production Release:** Q1 2027

---

**Quick Reference Version:** 1.0  
**Last Updated:** June 2026  
**Audience:** Development Team

For detailed information, see **PROJECT_DOCUMENTATION.md** and **ARCHITECTURE_DIAGRAM.md**
