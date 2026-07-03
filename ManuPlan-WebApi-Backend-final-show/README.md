# ManuPlan - Manufacturing Planning & Execution System
## Complete Documentation Index

Welcome to ManuPlan! This README serves as your entry point to the complete project documentation. Below you'll find links to detailed documentation for every aspect of the system.

---

## 📚 Documentation Files

### 1. **[PROJECT_DOCUMENTATION.md](./PROJECT_DOCUMENTATION.md)** - Main Project Overview
The comprehensive project documentation covering:
- Project overview and target users
- System architecture overview
- Complete backend services (11 microservices)
- API Gateway & routing configuration
- Authentication & authorization flows
- Database schema overview
- All API endpoints by service
- Frontend architecture (planned)
- Development setup instructions
- Known gaps & limitations
- Team roles & responsibilities

**Best for:** Understanding the complete system, getting started with development

---

### 2. **[ARCHITECTURE_DIAGRAM.md](./ARCHITECTURE_DIAGRAM.md)** - Visual Architecture
Detailed architecture diagrams and flows:
- System architecture overview (visual)
- Microservices communication flows
- Database architecture diagram
- API gateway routing matrix
- State management flow (frontend)
- Error handling & response formats
- Security architecture
- JWT token validation flows

**Best for:** Understanding system design, data flow, and security

---

### 3. **[DATABASE_SCHEMA.md](./DATABASE_SCHEMA.md)** - Database Reference
Complete database schema documentation:
- All database tables with column definitions
- Data types and constraints
- Indexes for performance
- Enum values for status fields
- Entity relationships
- Sample SQL queries
- Performance optimization tips
- Backup strategy

**Best for:** Database development, SQL queries, data modeling

---

### 4. **[QUICK_REFERENCE.md](./QUICK_REFERENCE.md)** - Quick Lookup Guide
Fast reference for common tasks:
- Service ports & URLs
- Quick start instructions
- Authentication details
- User roles summary
- Key entities & models
- API endpoints by service
- Database connections
- Common commands
- Troubleshooting guide

**Best for:** Quick lookups, during development, troubleshooting

---

## 🗺️ Quick Navigation

### By Role

**Frontend Developer?**
- Start → [QUICK_REFERENCE.md](./QUICK_REFERENCE.md) (Quick Start section)
- Then → [PROJECT_DOCUMENTATION.md](./PROJECT_DOCUMENTATION.md) (Frontend Architecture, Authentication)
- Reference → [QUICK_REFERENCE.md](./QUICK_REFERENCE.md) (API Endpoints section)

**Backend Developer?**
- Start → [PROJECT_DOCUMENTATION.md](./PROJECT_DOCUMENTATION.md) (System Architecture)
- Deep dive → [DATABASE_SCHEMA.md](./DATABASE_SCHEMA.md)
- Reference → [QUICK_REFERENCE.md](./QUICK_REFERENCE.md) (Database Connections)

**Database Administrator?**
- Start → [DATABASE_SCHEMA.md](./DATABASE_SCHEMA.md)
- Then → [PROJECT_DOCUMENTATION.md](./PROJECT_DOCUMENTATION.md) (Database Schema Overview)
- Reference → [QUICK_REFERENCE.md](./QUICK_REFERENCE.md) (Backup Strategy)

**System Architect?**
- Start → [ARCHITECTURE_DIAGRAM.md](./ARCHITECTURE_DIAGRAM.md)
- Then → [PROJECT_DOCUMENTATION.md](./PROJECT_DOCUMENTATION.md)
- Reference → All documents

**QA/Tester?**
- Start → [QUICK_REFERENCE.md](./QUICK_REFERENCE.md) (Test Login)
- Then → [PROJECT_DOCUMENTATION.md](./PROJECT_DOCUMENTATION.md) (API Endpoints)
- Reference → [QUICK_REFERENCE.md](./QUICK_REFERENCE.md) (Troubleshooting)

---

## 🚀 Getting Started in 5 Minutes

### Step 1: Clone the Repository
```bash
# Backend
git clone https://github.com/ManuPlan-Project/ManuPlan-WebApi-Backend.git
cd ManuPlan-WebApi-Backend/ManuplanBackend

# Frontend (separate repo)
git clone https://github.com/ManuPlan-Project/ManuPlan-Frontend.git
cd ManuPlan-Frontend
```

### Step 2: Start Backend Services
```powershell
# From ManuplanBackend directory
.\run-all-services.ps1

# Or manually
dotnet run --project ManuPlan.Gateway
dotnet run --project ManuPlan.IAMM
# ... etc for each service
```

### Step 3: Start Frontend
```bash
# From ManuPlan-Frontend directory
npm install
npm start
```

### Step 4: Access the Application
- Frontend: http://localhost:4200
- Gateway Swagger: http://localhost:5000/swagger/docs
- Login with: admin@manuplan.com / ManuPlan@123456

**See [QUICK_REFERENCE.md](./QUICK_REFERENCE.md) for detailed setup steps**

---

## 📊 System Overview at a Glance

| Component | Details |
|-----------|---------|
| **Backend Services** | 11 microservices on .NET 8 |
| **API Gateway** | Ocelot (Port 5000) |
| **Frontend** | Angular/React (Port 4200) |
| **Databases** | SQL Server (2 instances, 11 databases) |
| **Authentication** | JWT Bearer tokens (60 min expiry) |
| **User Roles** | 10 different roles |
| **Total Endpoints** | 100+ REST API endpoints |

---

## 🔑 Key Features

### Production Management
- **Work Order Management** - Create, track, and execute work orders
- **Production Logging** - Real-time production status updates
- **Operations Tracking** - Per-operation monitoring and metrics
- **Production Metrics** - Efficiency, quality, cycle time tracking

### Planning
- **Master Production Schedule (MPS)** - Demand planning
- **Material Requirements Planning (MRP)** - Bill of materials explosion
- **Planned Orders** - Material planning output

### Product Management
- **Product Catalog** - SKU, specifications, UOM
- **Bill of Materials (BOM)** - Component tracking with versions
- **Process Routings** - Manufacturing sequence and work centers

### Inventory
- **Stock Tracking** - On-hand, reserved, available quantities
- **Lot Management** - Traceability and expiry tracking
- **Stock Movements** - Receipts, consumption, transfers
- **Cycle Counts** - Inventory reconciliation

### Quality Management
- **Inspection Plans** - Receiving, in-process, final inspection
- **Inspection Results** - Record and track quality data
- **Non-Conformances** - Issue tracking with corrective actions
- **Quality Metrics** - Defect rates, yield, statistical measures

### Maintenance
- **Preventive Maintenance** - Scheduled maintenance plans
- **Maintenance Work Orders** - Track maintenance activities
- **Maintenance Requests** - Ad-hoc maintenance reporting

### Capacity Planning
- **Work Centers** - Define production capacity
- **Resource Allocation** - Assign resources to work orders
- **Shift Management** - Define working hours and capacity

### Financial
- **Cost Tracking** - Material, labor, overhead costs
- **Scrap Records** - Track and analyze waste
- **Cost Centers** - Budget allocation and tracking

### Reporting & Analytics
- **Custom Reports** - Production, quality, financial reports
- **KPI Dashboards** - Real-time performance metrics
- **Audit Trail** - Complete activity logging

---

## 🏗️ Architecture Highlights

### Microservices Architecture
- **11 independent services** running on separate ports
- **API Gateway** (Ocelot) for unified entry point
- **Horizontal scalability** - Services can be scaled independently
- **Decoupled services** - Minimal interdependencies

### Security
- **JWT Bearer Authentication** - Stateless token-based auth
- **Role-Based Access Control** - 10 user roles
- **Audit Logging** - Complete activity trail
- **CORS Protection** - Restricted to authorized frontend
- **Input Validation** - All endpoints validate input

### Database
- **Separate databases** per service (data isolation)
- **SQL Server** for reliability and enterprise features
- **Soft deletes** - Logical deletion for data safety
- **Optimized indexes** - Performance tuned queries
- **Referential integrity** - Foreign key constraints

### API
- **RESTful design** - Standard HTTP methods and status codes
- **Swagger/OpenAPI** - Auto-generated API documentation
- **Standard response format** - Consistent success/error responses
- **Comprehensive endpoints** - 100+ endpoints across services

---

## 🔐 Security Overview

### Authentication Flow
```
1. User login with email/password
2. Validate credentials
3. Generate JWT token (60 min expiry)
4. Return token to frontend
5. Frontend includes token in all requests
6. Gateway validates token signature, issuer, audience, expiry
7. Extract user ID and role from token
8. Perform authorization checks
```

### Authorization
- **Role-based access control** with 10 roles
- **Endpoint-level** authorization
- **Data-level** authorization (owned resources)

### Protection Measures
- ✅ HTTPS required in production
- ✅ SQL injection prevention (EF Core parameterized queries)
- ✅ XSS protection (API only, frontend responsible)
- ✅ CSRF protection (stateless JWT design)
- ✅ Input validation on all endpoints
- ✅ CORS restricted to authorized origins

---

## 📈 Development Workflow

### Typical Development Task
```
1. Read PROJECT_DOCUMENTATION.md - Understand feature requirements
2. Check QUICK_REFERENCE.md - Find relevant endpoints
3. Consult DATABASE_SCHEMA.md - Understand data model
4. Review ARCHITECTURE_DIAGRAM.md - Understand data flow
5. Implement feature
6. Test with Swagger/Postman
7. Test in UI
8. Commit with clear message
```

### Common Commands

**Backend:**
```powershell
# Build
dotnet build

# Test
dotnet test

# Run
dotnet run --project ManuPlan.Gateway

# Migrations
dotnet ef migrations add MigrationName --project ManuPlan.IAMM
dotnet ef database update --project ManuPlan.IAMM
```

**Frontend:**
```bash
# Install
npm install

# Run
npm start

# Build
npm run build

# Test
npm test

# Generate
ng generate component feature/component-name
```

---

## ⚠️ Known Limitations

### Backend (Frozen - Not Being Changed)
- ❌ No SSO implementation (backend missing)
- ❌ No MFA implementation (field exists but unused)
- ❌ No refresh token mechanism (60 min fixed expiry)
- ❌ No system health endpoint
- ❌ Services 9 & 10 not in startup script
- ⚠️ Role-based endpoint authorization not enforced

### Frontend (To Be Implemented)
- ⬜ Comprehensive error handling
- ⬜ Form validation
- ⬜ Pagination
- ⬜ Search & filter
- ⬜ Excel/PDF export
- ⬜ Real-time notifications
- ⬜ Mobile responsiveness

**Workarounds:** See [PROJECT_DOCUMENTATION.md](./PROJECT_DOCUMENTATION.md) Known Gaps section

---

## 🧪 Testing

### Backend Testing
```powershell
# Unit tests
dotnet test

# Specific test
dotnet test --filter Name~LoginTest

# Coverage
dotnet test /p:CollectCoverage=true
```

### Frontend Testing
```bash
# Unit tests
npm test

# E2E tests
npm run e2e

# Coverage
npm run test:coverage
```

### Manual Testing
1. Use Swagger: http://localhost:5000/swagger/docs
2. Use Postman: Import from GitHub repo
3. Test in browser: http://localhost:4200

---

## 📞 Getting Help

### Debugging Tips

1. **Check service logs** - Console output shows errors
2. **Verify port availability** - See QUICK_REFERENCE ports
3. **Check database connection** - QUICK_REFERENCE has connection strings
4. **Review API response** - Check response format in ARCHITECTURE_DIAGRAM
5. **Check JWT token** - Use jwt.io to decode token claims

### Common Issues

| Problem | Solution |
|---------|----------|
| "Connection refused" | Check if service is running on correct port |
| "Invalid token" | Token expired or secret key mismatch |
| "CORS error" | Frontend not on localhost:4200 |
| "Database not found" | Run migrations with ef |
| "401 Unauthorized" | Login again, token may have expired |
| "403 Forbidden" | User role doesn't have permission |

See [QUICK_REFERENCE.md](./QUICK_REFERENCE.md) Troubleshooting section for more

---

## 📅 Project Timeline

- **Backend Complete:** June 2025 ✅
- **Phase 1 Frontend:** Q3 2026 🔄
- **Phase 2 Frontend:** Q4 2026 ⏳
- **Production Release:** Q1 2027 📅

---

## 👥 Team

| Role | Person | Modules |
|------|--------|---------|
| Backend Lead | Divyansh Saxena | IAM, ProductBOM, Planning, Execution |
| Frontend Lead | [TBD] | All frontend modules |
| QA Lead | [TBD] | Testing & quality assurance |
| DevOps Lead | [TBD] | Deployment & infrastructure |

---

## 📚 Additional Resources

### External Documentation
- [.NET 8 Documentation](https://learn.microsoft.com/en-us/dotnet/)
- [Entity Framework Core](https://learn.microsoft.com/en-us/ef/core/)
- [Ocelot API Gateway](https://ocelot.readthedocs.io/)
- [Angular Documentation](https://angular.io/docs)
- [React Documentation](https://react.dev/)

### Internal Resources
- GitHub: https://github.com/ManuPlan-Project/
- Test Data: [See QUICK_REFERENCE.md](./QUICK_REFERENCE.md) Default Test User

---

## 📋 Checklist for New Developers

- [ ] Read [QUICK_REFERENCE.md](./QUICK_REFERENCE.md) Getting Started
- [ ] Clone both repositories (backend & frontend)
- [ ] Set up databases (SQL Server instances)
- [ ] Start all backend services
- [ ] Start frontend
- [ ] Test login with admin account
- [ ] Explore Swagger API docs
- [ ] Run unit tests
- [ ] Read relevant service documentation in PROJECT_DOCUMENTATION.md
- [ ] Set up IDE (Visual Studio / VS Code)
- [ ] Configure git (user.name, user.email)
- [ ] Read contribution guidelines

---

## 🎯 Next Steps

1. **Beginner?** Start with [QUICK_REFERENCE.md](./QUICK_REFERENCE.md)
2. **Backend?** Read [PROJECT_DOCUMENTATION.md](./PROJECT_DOCUMENTATION.md) Backend Services
3. **Frontend?** Read [PROJECT_DOCUMENTATION.md](./PROJECT_DOCUMENTATION.md) Frontend Architecture
4. **Architecture?** Read [ARCHITECTURE_DIAGRAM.md](./ARCHITECTURE_DIAGRAM.md)
5. **Database?** Read [DATABASE_SCHEMA.md](./DATABASE_SCHEMA.md)

---

## 📝 Documentation Maintenance

These documents are living documentation and should be updated when:
- New services are added
- API endpoints change
- Database schema changes
- New deployment steps are added
- Known issues are resolved

Last Updated: **June 2026**  
Version: **1.0 - Complete**  
Status: **Ready for Team Use**

---

## 📄 License & Ownership

**Project:** ManuPlan - Manufacturing Planning & Execution System  
**Owner:** Divyansh Saxena  
**Organization:** ManuPlan Project  
**Repository:** https://github.com/ManuPlan-Project/

---

**Welcome to the ManuPlan team! Happy coding! 🚀**

For questions, refer to the documentation index above or contact your team lead.
