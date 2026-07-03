import { Routes } from '@angular/router';
import { AppShell } from './layout/app-shell/app-shell';
import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';

export const routes: Routes = 
[
  {
    path: 'login',
    // loadComponent: loads the chunk only on demand (code splitting)
    loadComponent: () =>
      import('./features/auth/login/login').then(m => m.Login),
  },
  {
    path: 'forgot-password',
    loadComponent: () =>
      import('./features/auth/forgot-password/forgot-password').then(m => m.ForgotPassword),
  },
  {
    // AppShell wraps all protected pages; authGuard blocks unauthenticated users
    path: '',
    component: AppShell,
    canActivate: [authGuard],
    children: 
    [

      // ── Admin routes ────────────────────────────────────────────
      {
        path: 'dashboard',
        canActivate: [roleGuard(['Admin'])], // only Admin role may enter
        loadComponent: () =>
          import('./features/admin/admin-dashboard').then(m => m.AdminDashboard),
      },
      {
        path: 'users',
        canActivate: [roleGuard(['Admin'])],
        loadComponent: () =>
          import('./features/admin/users/users').then(m => m.Users),
      },
      {
        path: 'audit-log',
        canActivate: [roleGuard(['Admin', 'Auditor'])],
        loadComponent: () =>
          import('./features/admin/audit-log/audit-log').then(m => m.AuditLog),
      },
      {
        path: 'settings',
        canActivate: [roleGuard(['Admin'])],
        loadComponent: () =>
          import('./features/admin/settings/settings').then(m => m.Settings),
      },

      // ── Planner routes (Mohit) ──────────────────────────────────
      {
        path: 'planner-dashboard',
        canActivate: [roleGuard(['Planner'])],
        loadComponent: () =>
          import('./features/planner/planner-dashboard').then(m => m.PlannerDashboard),
      },
      {
        path: 'boms',
        canActivate: [roleGuard(['Planner'])],
        loadComponent: () =>
          import('./features/planner/boms/boms-page').then(m => m.BomsPage),
      },
      {
        path: 'mps',
        canActivate: [roleGuard(['Planner'])],
        loadComponent: () =>
          import('./features/planner/mps-page/mps-page').then(m => m.MpsPage),
      },
      {
        path: 'mrp-runs',
        canActivate: [roleGuard(['Planner'])],
        loadComponent: () =>
          import('./features/planner/mrp-runs/mrp-runs-page').then(m => m.MrpRunsPage),
      },
      {
        path: 'planned-orders',
        canActivate: [roleGuard(['Planner', 'Supervisor'])],
        loadComponent: () =>
          import('./features/planner/planned-orders/planned-orders-page').then(m => m.PlannedOrdersPage),
      },
      {
        path: 'products',
        canActivate: [roleGuard(['Planner'])],
        loadComponent: () =>
          import('./features/planner/products/products-page').then(m => m.ProductsPage),
      },
      {
        path: 'routings',
        canActivate: [roleGuard(['Planner', 'Supervisor'])],
        loadComponent: () =>
          import('./features/planner/routings/routings-page').then(m => m.RoutingsPage),
      },
      {
        path: 'work-centers',
        canActivate: [roleGuard(['Planner', 'Supervisor', 'Maintenance'])],
        loadComponent: () =>
          import('./features/planner/work-centers/work-centers-page').then(m => m.WorkCentersPage),
      },

      // ── Operator routes ─────────────────────────────────────────
      {
        path: 'operator-dashboard',
        canActivate: [roleGuard(['Operator'])],
        loadComponent: () =>
          import('./features/operator/operator-dashboard').then(m => m.OperatorDashboard),
      },

      // ── Teammate dashboard placeholders ────────────────────────
      // Mohit:    /supervisor-dashboard, /quality-dashboard
      // Shantanu: /finance-dashboard, /warehouse-dashboard, /maintenance-dashboard
      // Tarun:    /auditor-dashboard

      // ── Work Execution pages ─────────────────────────────────────
      {
        path: 'work-orders',
        canActivate: [roleGuard(['Operator', 'Supervisor'])],
        loadComponent: () =>
          import('./features/work-execution/work-orders/work-orders-page').then(m => m.WorkOrdersPage),
      },
      {
        path: 'work-operations',
        canActivate: [roleGuard(['Operator', 'Supervisor'])],
        loadComponent: () =>
          import('./features/work-execution/work-operations/work-operations-page').then(m => m.WorkOperationsPage),
      },
      {
        path: 'production-logs',
        canActivate: [roleGuard(['Operator', 'Supervisor'])],
        loadComponent: () =>
          import('./features/work-execution/production-logs/production-logs-page').then(m => m.ProductionLogsPage),
      },

      // ── Quality Management ──────────────────────────────────────
      {
        path: 'inspection-plans',
        canActivate: [roleGuard(['Admin', 'Quality', 'Supervisor', 'Planner'])],
        loadComponent: () =>
          import('./features/quality/inspection-plans/inspection-plans-page').then(m => m.InspectionPlansPage),
      },
      {
        path: 'inspection-results',
        canActivate: [roleGuard(['Admin', 'Quality', 'Supervisor', 'Operator'])],
        loadComponent: () =>
          import('./features/quality/inspection-results/inspection-results-page').then(m => m.InspectionResultsPage),
      },
      {
        path: 'non-conformances',
        canActivate: [roleGuard(['Admin', 'Quality', 'Supervisor', 'Auditor', 'Operator'])],
        loadComponent: () =>
          import('./features/quality/non-conformances/non-conformances-page').then(m => m.NonConformancesPage),
      },

      // ── Inventory ───────────────────────────────────────────────
      {
        path: 'inventory',
        canActivate: [roleGuard(['Admin', 'Supervisor', 'Material', 'Planner', 'Finance'])],
        loadComponent: () =>
          import('./features/inventory/inventory-page/inventory-page').then(m => m.InventoryPage),
      },
      {
        path: 'movements',
        canActivate: [roleGuard(['Admin', 'Supervisor', 'Material', 'Planner', 'Finance'])],
        loadComponent: () =>
          import('./features/inventory/movements/movements-page').then(m => m.MovementsPage),
      },
      {
        path: 'locations',
        canActivate: [roleGuard(['Admin', 'Supervisor', 'Material', 'Planner', 'Finance'])],
        loadComponent: () =>
          import('./features/inventory/locations/locations-page').then(m => m.LocationsPage),
      },
      {
        path: 'cycle-counts',
        canActivate: [roleGuard(['Admin', 'Supervisor', 'Material'])],
        loadComponent: () =>
          import('./features/inventory/cycle-counts/cycle-counts-page').then(m => m.CycleCountsPage),
      },
      {
        path: 'lot-thresholds',
        canActivate: [roleGuard(['Admin', 'Planner', 'Material'])],
        loadComponent: () =>
          import('./features/inventory/threshold-management/threshold-management').then(m => m.ThresholdManagement),
      },

      // ── Maintenance ──────────────────────────────────────────────
      {
        path: 'maintenance-plans',
        canActivate: [roleGuard(['Admin', 'Maintenance', 'Supervisor'])],
        loadComponent: () =>
          import('./features/maintenance/maintenance-plans/maintenance-plans-page').then(m => m.MaintenancePlansPage),
      },
      {
        path: 'maintenance-orders',
        canActivate: [roleGuard(['Admin', 'Maintenance', 'Supervisor', 'Operator'])],
        loadComponent: () =>
          import('./features/maintenance/maintenance-orders/maintenance-orders-page').then(m => m.MaintenanceOrdersPage),
      },

      // ── Capacity Planning ────────────────────────────────────────
      {
        path: 'resource-allocation',
        canActivate: [roleGuard(['Supervisor'])],
        loadComponent: () =>
          import('./features/work-execution/resource-allocation/resource-allocation-page').then(m => m.ResourceAllocationPage),
      },

      // ── CSFR Costing (Finance) ──────────────────────────────────
      {
        path: 'finance-dashboard',
        canActivate: [roleGuard(['Admin', 'Finance'])],
        loadComponent: () =>
          import('./features/costing/finance-dashboard/finance-dashboard').then(m => m.FinanceDashboard),
      },
      {
        path: 'cost-centers',
        canActivate: [roleGuard(['Admin', 'Finance', 'Auditor'])],
        loadComponent: () =>
          import('./features/costing/cost-centers/cost-centers-page').then(m => m.CostCentersPage),
      },
      {
        path: 'production-costs',
        canActivate: [roleGuard(['Admin', 'Finance', 'Auditor'])],
        loadComponent: () =>
          import('./features/costing/production-costs/production-costs-page').then(m => m.ProductionCostsPage),
      },
      {
        path: 'scrap-records',
        canActivate: [roleGuard(['Admin', 'Finance', 'Auditor', 'Supervisor', 'Quality', 'Operator'])],
        loadComponent: () =>
          import('./features/costing/scrap-records/scrap-records-page').then(m => m.ScrapRecordsPage),
      },
      {
        path: 'costing-reports',
        canActivate: [roleGuard(['Admin', 'Finance', 'Auditor'])],
        loadComponent: () =>
          import('./features/costing/costing-reports/costing-reports-page').then(m => m.CostingReportsPage),
      },

      // ── Reporting & KPI (Tarun) ─────────────────────────────────
      {
        path: 'kpis',
        canActivate: [roleGuard(['Admin', 'Planner', 'Supervisor', 'Finance', 'Auditor', 'Quality'])],
        loadComponent: () =>
          import('./features/reporting/kpis/kpis-page').then(m => m.KpisPage),
      },
      {
        path: 'reports',
        canActivate: [roleGuard(['Admin', 'Planner', 'Supervisor', 'Finance', 'Auditor', 'Quality'])],
        loadComponent: () =>
          import('./features/reporting/reports/reports-page').then(m => m.ReportsPage),
      },
      {
        path: 'audit-packages',
        canActivate: [roleGuard(['Admin', 'Auditor', 'Finance'])],
        loadComponent: () =>
          import('./features/reporting/audit-packages/audit-packages-page').then(m => m.AuditPackagesPage),
      },

      // ── Supervisor routes ────────────────────────────────────────
      {
        path: 'supervisor-dashboard',
        canActivate: [roleGuard(['Supervisor'])],
        loadComponent: () =>
          import('./features/supervisor/supervisor-dashboard').then(m => m.SupervisorDashboard),
      },
      {
        path: 'quality-dashboard',
        canActivate: [roleGuard(['Admin', 'Quality', 'Supervisor'])],
        loadComponent: () =>
          import('./features/quality/quality-dashboard/quality-dashboard').then(m => m.QualityDashboard),
      },
      {
        path: 'maintenance-dashboard',
        canActivate: [roleGuard(['Admin', 'Maintenance', 'Supervisor'])],
        loadComponent: () =>
          import('./features/maintenance/maintenance-dashboard/maintenance-dashboard').then(m => m.MaintenanceDashboard),
      },
      {
        path: 'material-dashboard',
        canActivate: [roleGuard(['Admin', 'Material', 'Supervisor'])],
        loadComponent: () =>
          import('./features/inventory/material-dashboard/material-dashboard').then(m => m.MaterialDashboard),
      },
      {
        path: 'auditor-dashboard',
        canActivate: [roleGuard(['Admin', 'Auditor'])],
        loadComponent: () =>
          import('./features/reporting/auditor-dashboard/auditor-dashboard').then(m => m.AuditorDashboard),
      },

      // ── Shared (all roles) ──────────────────────────────────────
      {
        path: 'profile',
        loadComponent: () =>
          import('./features/profile/profile').then(m => m.Profile),
      },

      // Default child route redirects to the admin dashboard
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
    ],
  },

  { path: '**', redirectTo: '404' },
];
