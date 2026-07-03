# ManuPlan Architecture Diagrams

## 1. System Architecture Overview

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                           USER INTERFACE LAYER                              │
│                                                                              │
│  ┌────────────┐  ┌────────────┐  ┌────────────┐  ┌────────────────────┐   │
│  │   Admin    │  │  Operator  │  │  Planner   │  │   Quality Manager  │   │
│  │ Dashboard  │  │ Dashboard  │  │ Dashboard  │  │    Dashboard       │   │
│  └────────────┘  └────────────┘  └────────────┘  └────────────────────┘   │
│                                                                              │
│  (Port 4200 - Angular/React Web Application)                               │
└──────────────────────────────────┬──────────────────────────────────────────┘
                                   │
                                   │ HTTPS/JWT Bearer Token
                                   │
                    ┌──────────────▼──────────────┐
                    │   API GATEWAY (Port 5000)   │
                    │   Ocelot Router + Swagger   │
                    │  - Route aggregation        │
                    │  - JWT validation           │
                    │  - CORS handling            │
                    │  - Swagger documentation    │
                    └──────────────┬──────────────┘
                                   │
         ┌─────────────────────────┼─────────────────────────┬───────────────┐
         │                         │                         │               │
         ▼                         ▼                         ▼               ▼
    ┌─────────┐             ┌─────────────┐          ┌──────────┐      ┌──────────┐
    │   IAM   │             │ Product &   │          │ Planning │      │   Work   │
    │ Module  │             │    BOM      │          │ Module   │      │Execution │
    │(5001)   │             │   (5002)    │          │ (5003)   │      │ (5004)   │
    │         │             │             │          │          │      │          │
    │ Users   │             │ Products    │          │ MPS      │      │ Work     │
    │ Auth    │             │ BOMs        │          │ MRP      │      │ Orders   │
    │ Audit   │             │ Routings    │          │ Planned  │      │ Logs     │
    │         │             │             │          │ Orders   │      │ Metrics  │
    └─────────┘             └─────────────┘          └──────────┘      └──────────┘
         │                         │                         │               │
         │                         │                         │               │
    ┌────▼──────────┐        ┌────▼──────────┐        ┌─────▼──────┐  ┌────▼──────┐
    │  Inventory    │        │  Maintenance  │        │ Capacity   │  │  Quality  │
    │   Module      │        │    Module     │        │ Planning   │  │ Management│
    │   (5005)      │        │    (5006)     │        │   (5007)   │  │  (5008)   │
    │               │        │               │        │            │  │           │
    │ Stock         │        │ Maintenance   │        │ Work       │  │Inspection │
    │ Movements     │        │ Plans & WOs   │        │ Centers    │  │ Results   │
    │ Lots          │        │               │        │ Resources  │  │Non-conform│
    │ Counts        │        │               │        │            │  │           │
    └───────────────┘        └───────────────┘        └────────────┘  └───────────┘
         │                         │                         │               │
         │                         │                         │               │
    ┌────▼──────────┐        ┌────▼──────────┐        ┌─────▼──────┐  ┌────▼──────┐
    │   Costing     │        │  Reporting    │        │Notification│  │  Database │
    │   Module      │        │  & KPI Module │        │  & Tasks   │  │  Layer    │
    │   (5009)      │        │   (5010)      │        │  (5011)    │  │           │
    │               │        │               │        │            │  │  SQL      │
    │ Cost Centers  │        │ Reports       │        │ Notifications  │Server    │
    │ Prod Costs    │        │ KPIs          │        │ Tasks      │  │  Instance │
    │ Scrap Records │        │ Audit Package │        │            │  │  (x11)    │
    └───────────────┘        └───────────────┘        └────────────┘  └───────────┘
```

## 2. Microservices Communication Flow

### User Login & Authentication Flow

```
┌──────────────┐                                    ┌────────────────┐
│   Frontend   │                                    │  Gateway (5000)│
│   (Port 4200)│                                    └────────┬───────┘
└──────┬───────┘                                             │
       │                                                     │
       │  POST /login                                       │
       │  {email, password}                                │
       ├────────────────────────────────────────────────────►
       │                                                     │
       │                                                 ┌───▼────────┐
       │                                                 │ Routes to   │
       │                                                 │ IAM (5001)  │
       │                                                 └───┬────────┘
       │                                                     │
       │                                              ┌──────▼──────┐
       │                                              │  Auth       │
       │                                              │  Service    │
       │                                              │             │
       │                                              │ Validate    │
       │                                              │ credentials │
       │                                              │ Generate    │
       │                                              │ JWT token   │
       │                                              └──────┬──────┘
       │                                                     │
       │                                                  ┌──▼──┐
       │                                                  │IAMDB│
       │                                                  └─────┘
       │                                                     │
       │◄────────────────────────────────────────────────────
       │  {token: "eyJ..."}
       │
       │  Store token in localStorage
       │
       │
       │  GET /api/products
       │  Authorization: Bearer eyJ...
       ├────────────────────────────────────────────────────►
       │                                                     │
       │                              ┌──────────────────────┤
       │                              │ Validate JWT token   │
       │                              │ Extract userId,      │
       │                              │ email, role          │
       │                              └──────────┬───────────┤
       │                                         │           │
       │                              ┌──────────▼──────────┐
       │                              │ Route to ProductBOM │
       │                              │ Service (5002)      │
       │                              └──────┬──────────────┘
       │                                     │
       │                              ┌──────▼──────────┐
       │                              │ ProductBOM      │
       │                              │ Service         │
       │                              │                 │
       │                              │ Query products  │
       │                              └──────┬──────────┘
       │                                     │
       │                              ┌──────▼──────┐
       │                              │ProductBOMDB │
       │                              └──────┬──────┘
       │                                     │
       │◄────────────────────────────────────
       │  [{id, sku, title, ...}]
       │
       └─ Display products
```

### Work Order Creation Flow

```
┌──────────────────┐
│ Operator/Planner │
│   (Frontend)     │
└────────┬─────────┘
         │
         │ CREATE Work Order
         │ POST /manuplan/workexecution/work-orders
         │ {productId, qty, startDate, dueDate}
         │
         ├──────────────────────────────────────────┐
         │                                          │
         │                           ┌──────────────▼────────────┐
         │                           │   Gateway (5000)          │
         │                           │   Validates JWT           │
         │                           │   Routes to WorkExecution │
         │                           └──────────┬────────────────┘
         │                                      │
         │                           ┌──────────▼──────────────┐
         │                           │ WorkExecution (5004)    │
         │                           │                         │
         │                           │ 1. Validate input       │
         │                           │ 2. Check Product exists │
         │                           │    (calls ProductBOM    │
         │                           │     via HTTP)           │
         │                           └──────────┬──────────────┘
         │                                      │
         │                           ┌──────────▼──────────────┐
         │                           │ Fetch BOM & Routing     │
         │                           │ from ProductBOM (5002)  │
         │                           │ via HTTP                │
         │                           └──────────┬──────────────┘
         │                                      │
         │                           ┌──────────▼──────────────┐
         │                           │ Generate Work           │
         │                           │ Operations based on     │
         │                           │ Routing                 │
         │                           └──────────┬──────────────┘
         │                                      │
         │                           ┌──────────▼──────────────┐
         │                           │ Save to WorkExecutionDB │
         │                           └──────────┬──────────────┘
         │                                      │
         │◄─────────────────────────────────────
         │ {workOrderId, status: "Draft", ...}
         │
         │ Display confirmation
         │
         │ Release Work Order
         │ PUT /manuplan/workexecution/work-orders/{id}
         │ {status: "Released"}
         │
         ├──────────────────────────────────────────┐
         │                                          │
         │                           ┌──────────────▼────────────┐
         │                           │   WorkExecution (5004)    │
         │                           │                           │
         │                           │ 1. Update status to       │
         │                           │    "Released"             │
         │                           │ 2. Log to audit trail     │
         │                           │    (calls IAM for audit)  │
         │                           └──────────┬────────────────┘
         │                                      │
         │                           ┌──────────▼──────────────┐
         │                           │ Check inventory          │
         │                           │ Call Inventory (5005)    │
         │                           │ to reserve materials     │
         │                           └──────────┬──────────────┘
         │                                      │
         │◄─────────────────────────────────────
         │ Success
         │
         └─ Show Work Order is Released
            Ready for execution
```

## 3. Database Architecture

```
Server: LTIN666784\SQLEXPRESS          Server: LTIN689235\SQLEXPRESS
┌─────────────────────────────┐        ┌───────────────────────────────┐
│         IAMDB               │        │   ProductBOMDB                │
├─────────────────────────────┤        ├───────────────────────────────┤
│ - User (UserId, Email, Role)│        │ - Product (ProductID, SKU)    │
│ - AuditLog (LogId, Action)  │        │ - BOM (BOMID, ProductID)      │
│ - Role (RoleId, Name)       │        │ - BOMLine (JSON in BOM)       │
│                             │        │ - Routing (RoutingID)         │
└─────────────────────────────┘        │ - RoutingOperation (JSON)     │
                                       │                               │
                                       └───────────────────────────────┘

        │                                      │
        │                                      │
        └──────────────────┬───────────────────┘
                           │
        ┌──────────────────┴────────────────────┐
        │                                       │
        ▼                                       ▼
┌──────────────────┐               ┌──────────────────────────┐
│   PlanningDB     │               │   WorkExecutionDB        │
├──────────────────┤               ├──────────────────────────┤
│ - MPSRun         │               │ - WorkOrder              │
│ - PlannedOrder   │               │ - WorkOperation          │
│ - MRPRun         │               │ - ProductionLog          │
│                  │               │ - Metrics                │
└──────────────────┘               └──────────────────────────┘
        │                                  │
        └──────────────────┬───────────────┘
                           │
        ┌──────────────────┴────────────────────────┐
        │                                           │
        ▼                                           ▼
┌──────────────────┐               ┌──────────────────────────┐
│  InventoryDB     │               │   MaintenanceDB          │
├──────────────────┤               ├──────────────────────────┤
│ - Stock          │               │ - MaintenancePlan        │
│ - Lot            │               │ - MaintenanceWorkOrder   │
│ - StockMovement  │               │ - MaintenanceRequest     │
│ - Location       │               │                          │
│ - CycleCount     │               └──────────────────────────┘
│                  │
└──────────────────┘
        │
        ├─────────────────────────────────────┐
        │                                     │
        ▼                                     ▼
┌──────────────────┐               ┌──────────────────────────┐
│  CapacityDB      │               │    QualityDB             │
├──────────────────┤               ├──────────────────────────┤
│ - WorkCenter     │               │ - InspectionPlan         │
│ - Resource       │               │ - InspectionResult       │
│ - ResourceAlloc  │               │ - NonConformance         │
│ - Shift          │               │ - QualityMetrics         │
└──────────────────┘               └──────────────────────────┘
        │                                     │
        ├─────────────────────────────────────┤
        │                                     │
        ▼                                     ▼
┌──────────────────┐               ┌──────────────────────────┐
│    CostDB        │               │    ReportDB              │
├──────────────────┤               ├──────────────────────────┤
│ - CostCenter     │               │ - Report                 │
│ - ProductionCost │               │ - KPI                    │
│ - ScrapRecord    │               │ - AuditPackage           │
└──────────────────┘               └──────────────────────────┘
                                            │
                                            ▼
                                    ┌──────────────────────────┐
                                    │  NotificationDB          │
                                    ├──────────────────────────┤
                                    │ - Notification           │
                                    │ - Task                   │
                                    └──────────────────────────┘
```

## 4. API Gateway Routing Matrix

```
┌────────────────────────────────────────────────────────────────────┐
│                   FRONTEND REQUESTS (Port 4200)                     │
└────────────────┬─────────────────────────────────────────────────────┘
                 │
                 │ HTTPS + JWT Bearer Token
                 │
         ┌───────▼────────┐
         │  API Gateway   │
         │   (Port 5000)  │
         │   - Ocelot     │
         │   - Routing    │
         │   - JWT Checks │
         └───────┬────────┘
                 │
  ┌──────────────┼──────────────┬──────────────┬──────────────┐
  │              │              │              │              │
  ▼              ▼              ▼              ▼              ▼
/iam/*        /products/*    /planning/*    /workexecution/* /inventory/*
  │              │              │              │              │
  │ Routes to    │ Routes to    │ Routes to    │ Routes to    │ Routes to
  │ IAM (5001)   │ ProductBOM   │ Planning     │ WorkExecution│ Inventory
  │              │ (5002)       │ (5003)       │ (5004)       │ (5005)
  │              │              │              │              │
  ▼              ▼              ▼              ▼              ▼
POST/login   GET/products  GET/mps       GET/work-orders  GET/stock
POST/logout  POST/products POST/mps      POST/work-orders POST/movements
POST/verify- PUT/products  POST/mps/{id}  PUT/work-orders/{id}
otp          GET/boms       /run          POST/production-logs
GET/users    POST/boms      GET/mrp       GET/metrics
POST/users   PUT/boms/{id}  POST/mrp
PUT/users/{} DELETE/boms    GET/planned-
DELETE/users/{} GET/routings orders
             POST/routings
             etc...
  │              │              │              │              │
  └──────────────┼──────────────┴──────────────┴──────────────┘
                 │
     ┌───────────┼───────────┬───────────────┬──────────────┐
     │           │           │               │              │
     ▼           ▼           ▼               ▼              ▼
/maintenance/*  /capacity/*  /quality/*   /costing/*    /reporting/*
     │           │           │               │              │
     │ Routes    │ Routes    │ Routes       │ Routes        │ Routes
     │ to        │ to        │ to           │ to            │ to
     │ Mainten   │ Capacity  │ Quality      │ CSFR/Costing  │ Reporting
     │ (5006)    │ Planning  │ (5008)       │ (5009)        │ (5010)
     │           │ (5007)    │              │               │
     ▼           ▼           ▼              ▼               ▼
GET/plans    GET/work-    GET/inspection GET/cost-    GET/reports
POST/plans   centers      -plans         centers      POST/reports
GET/wos      POST/wc      POST/ip        POST/cc      GET/kpis
POST/wos     PUT/wc/{id}  GET/results    GET/p-costs  POST/kpis
etc...       GET/resource GET/results    POST/p-costs GET/audit-
             -alloc       PUT/results/{} GET/scrap    packages
             POST/ra      POST/nc        POST/scrap
             etc...       PUT/nc/{id}
                          etc...
```

## 5. State Management Flow (Frontend)

```
┌─────────────────────────────────────────────────────┐
│               Angular Component Tree                 │
│  AppComponent                                        │
│  ├── HeaderComponent (shared)                       │
│  ├── SidebarComponent (shared)                      │
│  │   ├── Dashboard Module                           │
│  │   ├── Production Module                          │
│  │   │   ├── WorkOrderListComponent                │
│  │   │   ├── WorkOrderDetailComponent              │
│  │   │   └── ProductionLogComponent                │
│  │   ├── Planning Module                            │
│  │   │   ├── MPSComponent                          │
│  │   │   ├── MRPComponent                          │
│  │   │   └── PlannedOrdersComponent                │
│  │   ├── Inventory Module                           │
│  │   ├── Quality Module                             │
│  │   ├── Maintenance Module                         │
│  │   ├── Capacity Module                            │
│  │   ├── Reporting Module                           │
│  │   └── Admin Module                               │
│  └── FooterComponent (shared)                       │
└─────────────────┬───────────────────────────────────┘
                  │
                  ▼
        ┌─────────────────────┐
        │   NgRx Store        │
        │   (State Management)│
        └─────────┬───────────┘
                  │
      ┌───────────┼───────────┬────────────┐
      │           │           │            │
      ▼           ▼           ▼            ▼
  ┌─────────┐ ┌────────┐ ┌─────────┐ ┌──────────┐
  │  Auth   │ │ Users  │ │Products │ │WorkOrders│
  │ Reducer │ │Reducer │ │ Reducer │ │ Reducer  │
  │         │ │        │ │         │ │          │
  │ State:  │ │State:  │ │State:   │ │State:    │
  │ ├Token  │ │├Users[]│ │├Products│ │├Orders[] │
  │ ├User   │ │├Loaded │ │├BOMs[]  │ │├Details {}
  │ └Roles[]│ │└Error  │ │└Routings│ │└Loading  │
  └─────────┘ └────────┘ └─────────┘ └──────────┘
      │           │           │            │
      │           │           │            │
      ▼           ▼           ▼            ▼
  ┌─────────────────────────────────────────────┐
  │         Selectors (getters)                 │
  │  - selectCurrentUser                        │
  │  - selectAllProducts                        │
  │  - selectWorkOrderById                      │
  │  etc...                                     │
  └─────────┬───────────────────────────────────┘
            │
            │ Observable stream
            │
  ┌─────────▼───────────────────────────────────┐
  │      Components (subscribe)                 │
  │  ProductListComponent                       │
  │  ├─ products$ = this.store.select(...)      │
  │  │  *ngFor="let p of products$ | async"    │
  │  └─ Displays products                       │
  └───────────────────────────────────────────┘
            │
            │ User interaction
            │
  ┌─────────▼───────────────────────────────────┐
  │  Actions (dispatched)                       │
  │  this.store.dispatch(new LoadUsers())       │
  │  this.store.dispatch(new CreateProduct(...))│
  └─────────┬───────────────────────────────────┘
            │
            ▼
  ┌─────────────────────────────────────────────┐
  │  Effects (side effects)                     │
  │  @Effect()                                  │
  │  loadUsers$ = this.actions$.pipe(          │
  │    ofType(ActionTypes.LoadUsers),          │
  │    switchMap(() =>                          │
  │      this.userService.getUsers()           │
  │    ),                                       │
  │    map(users =>                             │
  │      new LoadUsersSuccess(users)           │
  │    )                                        │
  │  );                                         │
  └──────────┬───────────────────────────────────┘
             │
             ▼
  ┌──────────────────────────────────────────────┐
  │  API Service (HTTP calls)                    │
  │  userService.getUsers()                      │
  │    ├─ Adds JWT token to headers             │
  │    ├─ Calls http.get(apiUrl)               │
  │    └─ Returns Observable                    │
  └──────────┬───────────────────────────────────┘
             │
             ▼
  ┌──────────────────────────────────────────────┐
  │  API Gateway (Port 5000)                     │
  │  Validates JWT, routes to backend           │
  └──────────────────────────────────────────────┘
```

## 6. Error Handling & Response Format

```
┌──────────────────────────────────────────────────────┐
│           Standard API Response Format               │
├──────────────────────────────────────────────────────┤
│                                                      │
│  SUCCESS RESPONSE (200, 201)                       │
│  ────────────────────────────────────────────────  │
│  {                                                   │
│    "success": true,                                │
│    "data": { ... },                                │
│    "message": "Operation successful"               │
│  }                                                   │
│                                                      │
│  ERROR RESPONSE (400, 401, 403, 500)              │
│  ────────────────────────────────────────────────  │
│  {                                                   │
│    "success": false,                               │
│    "data": null,                                   │
│    "message": "User already exists",               │
│    "errorCode": "USER_DUPLICATE"                   │
│  }                                                   │
│                                                      │
└──────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────┐
│           Common HTTP Status Codes                    │
├──────────────────────────────────────────────────────┤
│                                                      │
│  200 OK                 - Request successful        │
│  201 Created            - Resource created          │
│  204 No Content         - Deleted successfully      │
│  400 Bad Request        - Invalid input             │
│  401 Unauthorized       - Missing/invalid JWT       │
│  403 Forbidden          - Insufficient permissions  │
│  404 Not Found          - Resource not found        │
│  409 Conflict           - Duplicate resource        │
│  500 Server Error       - Backend error             │
│  503 Service Unavailable- Service down              │
│                                                      │
└──────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────┐
│       Frontend Error Handling Strategy               │
├──────────────────────────────────────────────────────┤
│                                                      │
│  1. HTTP Interceptor catches errors                │
│  2. Check error code/status                        │
│  3. Route-specific handling:                       │
│     ├─ 401: Logout user, redirect to login       │
│     ├─ 403: Show "Access Denied" message          │
│     ├─ 404: Show "Not Found" message              │
│     ├─ 400: Display form validation errors        │
│     └─ 500: Show "Server Error, try again"        │
│  4. Toast/snackbar notification to user           │
│  5. Log error to monitoring system                │
│                                                      │
└──────────────────────────────────────────────────────┘
```

## 7. Security Architecture

```
┌────────────────────────────────────────────────────────────┐
│                    SECURITY LAYERS                         │
└────────────────────────────────────────────────────────────┘

1. TRANSPORT LAYER
   ├─ HTTPS only (TLS 1.2+)
   ├─ Certificate validation
   └─ No sensitive data in URLs

2. AUTHENTICATION LAYER
   ├─ JWT Bearer tokens
   ├─ Tokens expire in 60 minutes
   ├─ HMAC-SHA256 signature validation
   └─ Claims: sub, email, role, iat, exp, iss, aud

3. AUTHORIZATION LAYER
   ├─ Role-based access control (10 roles)
   ├─ Endpoint-level authorization
   ├─ Resource-level authorization (owned by user)
   └─ Feature flags for role-specific UI

4. DATA LAYER
   ├─ Parameterized queries (prevent SQL injection)
   ├─ Entity Framework Core ORM
   ├─ Input validation on all endpoints
   └─ Output filtering (no sensitive data)

5. LOGGING & AUDIT
   ├─ All actions logged to AuditLog table
   ├─ User ID tracked in all modifications
   ├─ Timestamp recorded for all actions
   ├─ Action type recorded (Create/Update/Delete)
   └─ Changes stored as JSON

6. INFRASTRUCTURE
   ├─ CORS restricted to localhost:4200
   ├─ Rate limiting (future enhancement)
   ├─ CSRF protection (future enhancement)
   ├─ Input size limits
   └─ SQL Server hardened configuration

┌────────────────────────────────────────────────────────────┐
│              JWT TOKEN VALIDATION FLOW                      │
└────────────────────────────────────────────────────────────┘

   Frontend                Gateway (5000)            Backend
      │                         │                       │
      │ REQUEST +               │                       │
      │ Auth: Bearer token      │                       │
      ├────────────────────────►│                       │
      │                         │ 1. Extract token     │
      │                         │    from header       │
      │                         │                       │
      │                         │ 2. Decode token      │
      │                         │    (no verification) │
      │                         │                       │
      │                         │ 3. Verify signature  │
      │                         │    using secret key  │
      │                         │                       │
      │                         │ 4. Check issuer      │
      │                         │    ("ManuPlan.IAM")  │
      │                         │                       │
      │                         │ 5. Check audience    │
      │                         │    ("ManuPlan")      │
      │                         │                       │
      │                         │ 6. Check expiration  │
      │                         │    (iat < now < exp) │
      │                         │                       │
      │                         │ 7. Extract claims    │
      │                         │    (userId, role)    │
      │                         │                       │
      │                         │ 8. Add to request    │
      │                         │    context           │
      │                         │                       │
      │                         │ ✓ VALID             │
      │                         ├──────────────────────►
      │                         │                       │ Process
      │                         │                       │ request
      │◄────────────────────────┼───────────────────────┤
      │ RESPONSE 200 OK         │                       │
      │                         │                       │

┌────────────────────────────────────────────────────────────┐
│        INVALID JWT SCENARIOS & RESPONSES                   │
└────────────────────────────────────────────────────────────┘

   Scenario                         Response
   ──────────────────────────────   ─────────────────────
   No token provided                401 Unauthorized
   Token expired                    401 Unauthorized
   Invalid signature                401 Unauthorized
   Wrong issuer                     401 Unauthorized
   Wrong audience                   401 Unauthorized
   Malformed token                  401 Unauthorized
   User not found (token valid)     401 Unauthorized
   User inactive/suspended          403 Forbidden
   Insufficient role permissions    403 Forbidden
```

---

**Document Version:** 1.0  
**Architecture Type:** Microservices with API Gateway Pattern  
**Data Flow:** Request/Response based (future: add WebSocket for real-time)  
**Scalability:** Horizontal scaling ready (stateless services)
