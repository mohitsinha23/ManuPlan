import { Component, inject, computed, signal, effect } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { TranslocoModule } from '@jsverse/transloco';
import { AuthService, UserRole } from '../../core/auth/auth.service';
import {
  TablerIconComponent,
  IconDashboard, IconUsers, IconHistory, IconSettings,
  IconPackage, IconBinaryTree, IconRoute,
  IconCalendarTime, IconReload, IconListCheck,
  IconClipboardList, IconTool, IconChartLine,
  IconPackages, IconArrowsExchange, IconMapPin, IconClipboardData,
  IconCalendar, IconAlertTriangle,
  IconBuilding,
  IconShieldCheck, IconChecklist,
  IconBuildingBank, IconCoin, IconChartBar, IconChartPie,
  IconReport, IconFileCertificate,
  IconSparkles, IconBolt,
  IconChevronDown, IconLayoutSidebarLeftCollapse, IconLayoutSidebarLeftExpand,
} from '@tabler/icons-angular';

// A single navigation entry — either a section header (has section/sectionKey) or a nav link (has route).
export interface NavItem {
  label?:      string;
  labelKey?:   string;   // transloco key e.g. 'sidebar.nav.dashboard'
  route?:      string;
  icon?:       any;
  section?:    string;
  sectionKey?: string;   // transloco key e.g. 'sidebar.sections.iam'
  badge?:      string;
  badgeColor?: 'red' | 'purple';
}

/** Section + its children — derived by groupItems() from a flat NavItem[]. */
export interface NavGroup {
  section:    string;
  sectionKey: string;
  items:      NavItem[];
}

// localStorage keys for persisting sidebar UI state across page refreshes.
const LS_COLLAPSED         = 'manuplan.sidebar.collapsed';
const LS_COLLAPSED_SECTIONS = 'manuplan.sidebar.collapsedSections';

@Component({
  selector: 'app-sidebar',
  standalone: true,
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.scss',
  imports: [RouterLink, RouterLinkActive, TablerIconComponent, TranslocoModule],
})
export class Sidebar {
  // ── Dependencies ─────────────────────────────────────────
  readonly auth = inject(AuthService); // provides current user + role

  // ── Nav data ──────────────────────────────────────────────
  // Rebuilds nav items whenever the logged-in user's role changes.
  readonly navItems = computed<NavItem[]>(() =>
    this.navForRole(this.auth.user()?.role) // safe navigation if null
  );

  /** Flat NavItem[] grouped into [{section, items[]}] for the collapsible UI. */
  readonly navGroups = computed<NavGroup[]>(() => this.groupItems(this.navItems()));

  // ── Collapse state (icon-only sidebar) ─────────────────────
  // Initialise from localStorage so the sidebar remembers its state after refresh.
  readonly collapsed = signal<boolean>(this.readBool(LS_COLLAPSED, false));

  toggleCollapsed(): void {
    const next = !this.collapsed();
    this.collapsed.set(next);
    // Ignore write errors (e.g. private browsing with storage disabled).
    try { localStorage.setItem(LS_COLLAPSED, JSON.stringify(next)); } catch {}
  }

  // ── Section collapse state (per-section toggle) ────────────
  readonly collapsedSections = signal<Set<string>>(this.readSet(LS_COLLAPSED_SECTIONS));

  // Mutate a new Set so Angular's signal change detection fires.
  toggleSection(sectionKey: string): void {
    const s = new Set(this.collapsedSections());
    if (s.has(sectionKey)) s.delete(sectionKey); else s.add(sectionKey);
    this.collapsedSections.set(s);
    try { localStorage.setItem(LS_COLLAPSED_SECTIONS, JSON.stringify([...s])); } catch {}
  }

  isSectionOpen(sectionKey: string): boolean {
    return !this.collapsedSections().has(sectionKey);
  }

  // ── Icon references ───────────────────────────────────────
  // Stored as class fields so the template can reference them without imports.
  readonly sparklesIcon = IconSparkles;
  readonly boltIcon     = IconBolt;
  readonly chevronIcon  = IconChevronDown;
  readonly collapseIcon = IconLayoutSidebarLeftCollapse;
  readonly expandIcon   = IconLayoutSidebarLeftExpand;

  constructor() {
    // Reflect collapsed state on <body> so app-shell can resize the sidebar lane.
    effect(() => {
      document.body.classList.toggle('sidebar-collapsed', this.collapsed());
    });
  }

  // ── Label helpers ─────────────────────────────────────────
  // Return the transloco key when available; fall back to the raw string for non-i18n labels.
  getSectionText(item: NavItem): string {
    return item.sectionKey || item.section || '';
  }

  getNavText(item: NavItem): string {
    return item.labelKey || item.label || '';
  }

  /** Flatten the flat NavItem[] into [{section, items[]}]. */
  private groupItems(flat: NavItem[]): NavGroup[] {
    const groups: NavGroup[] = [];
    let current: NavGroup | null = null;
    for (const it of flat) {
      // A section header item starts a new group; following items without a section belong to it.
      if (it.section || it.sectionKey) {
        current = {
          section:    it.section    ?? '',
          sectionKey: it.sectionKey ?? it.section ?? '',
          items:      [],
        };
        groups.push(current);
      } else if (current) {
        current.items.push(it);
      }
    }
    return groups;
  }

  // Safely read a boolean from localStorage, returning fallback if missing or invalid JSON.
  private readBool(key: string, fallback: boolean): boolean {
    try {
      const raw = localStorage.getItem(key);
      return raw == null ? fallback : JSON.parse(raw) === true;
    } catch { return fallback; }
  }

  // Safely read an array from localStorage and return it as a Set.
  private readSet(key: string): Set<string> {
    try {
      const raw = localStorage.getItem(key);
      const arr = raw ? JSON.parse(raw) : [];
      return new Set(Array.isArray(arr) ? arr : []);
    } catch { return new Set(); }
  }

  // Routes the current user role to its tailored nav definition.
  private navForRole(role: UserRole | undefined): NavItem[] {
    switch (role?.toLowerCase()) {
      case 'admin':       return this.adminNav();
      case 'auditor':     return this.auditorNav();
      case 'planner':     return this.plannerNav();
      case 'supervisor':  return this.supervisorNav();
      case 'operator':    return this.operatorNav();
      case 'quality':     return this.qualityNav();
      case 'material':    return this.materialNav();
      case 'maintenance': return this.maintenanceNav();
      case 'finance':     return this.financeNav();
      default:
        // Unauthenticated or unknown role — show dashboard only.
        return [
          { section: 'Main', sectionKey: 'sidebar.sections.main' },
          { label: 'Dashboard', labelKey: 'sidebar.nav.dashboard', route: '/dashboard', icon: IconDashboard },
        ];
    }
  }

  /* ── Role-specific nav definitions ─────────────────────────────────
     Each method returns a flat NavItem[] where section-header objects
     act as dividers. groupItems() later converts them to NavGroup[].    */

  private adminNav(): NavItem[] {
    return [
      { section: 'IAM',            sectionKey: 'sidebar.sections.iam' },
      { label: 'Dashboard',    labelKey: 'sidebar.nav.dashboard',    route: '/dashboard',   icon: IconDashboard },
      { label: 'Users',        labelKey: 'sidebar.nav.users',        route: '/users',       icon: IconUsers },
      { label: 'Audit Log',    labelKey: 'sidebar.nav.auditLog',     route: '/audit-log',   icon: IconHistory },

      { section: 'Product & BOM',  sectionKey: 'sidebar.sections.productBom' },
      { label: 'Products',     labelKey: 'sidebar.nav.products',     route: '/products',    icon: IconPackage },
      { label: 'BOMs',         labelKey: 'sidebar.nav.boms',         route: '/boms',        icon: IconBinaryTree },
      { label: 'Routings',     labelKey: 'sidebar.nav.routings',     route: '/routings',    icon: IconRoute },

      { section: 'Planning',       sectionKey: 'sidebar.sections.planning' },
      { label: 'MPS',            labelKey: 'sidebar.nav.mps',            route: '/mps',             icon: IconCalendarTime },
      { label: 'MRP Runs',       labelKey: 'sidebar.nav.mrpRuns',        route: '/mrp-runs',        icon: IconReload },
      { label: 'Planned Orders', labelKey: 'sidebar.nav.plannedOrders',  route: '/planned-orders',  icon: IconListCheck },

      { section: 'Work Execution', sectionKey: 'sidebar.sections.workExecution' },
      { label: 'Work Orders',  labelKey: 'sidebar.nav.workOrders',   route: '/work-orders',     icon: IconClipboardList },
      { label: 'Operations',   labelKey: 'sidebar.nav.operations',   route: '/work-operations', icon: IconTool },
      { label: 'Prod. Logs',   labelKey: 'sidebar.nav.prodLogs',     route: '/production-logs', icon: IconChartLine },

      { section: 'Inventory',      sectionKey: 'sidebar.sections.inventory' },
      { label: 'Inventory',     labelKey: 'sidebar.nav.inventory',     route: '/inventory',      icon: IconPackages },
      { label: 'Movements',     labelKey: 'sidebar.nav.movements',     route: '/movements',      icon: IconArrowsExchange },
      { label: 'Locations',     labelKey: 'sidebar.nav.locations',     route: '/locations',      icon: IconMapPin },
      { label: 'Cycle Counts',  labelKey: 'sidebar.nav.cycleCounts',   route: '/cycle-counts',   icon: IconClipboardData },
      { label: 'Lot Thresholds', labelKey: 'sidebar.nav.lotThresholds', route: '/lot-thresholds', icon: IconAlertTriangle },

      { section: 'Maintenance',    sectionKey: 'sidebar.sections.maintenance' },
      { label: 'Plans',        labelKey: 'sidebar.nav.plans',        route: '/maintenance-plans',  icon: IconCalendar },
      { label: 'Work Orders',  labelKey: 'sidebar.nav.workOrders',   route: '/maintenance-orders', icon: IconAlertTriangle },

      { section: 'Capacity',       sectionKey: 'sidebar.sections.capacity' },
      { label: 'Work Centers',        labelKey: 'sidebar.nav.workCenters',        route: '/work-centers',        icon: IconBuilding },
      { label: 'Resource Allocation', labelKey: 'sidebar.nav.resourceAllocation', route: '/resource-allocation', icon: IconChartLine },

      { section: 'Quality',        sectionKey: 'sidebar.sections.quality' },
      { label: 'Inspection Plans', labelKey: 'sidebar.nav.inspectionPlans',  route: '/inspection-plans',   icon: IconShieldCheck },
      { label: 'Results',          labelKey: 'sidebar.nav.inspectionResults', route: '/inspection-results', icon: IconChecklist },
      { label: 'Non-Conformances', labelKey: 'sidebar.nav.nonConformances',  route: '/non-conformances',   icon: IconAlertTriangle },

      { section: 'Costing',        sectionKey: 'sidebar.sections.costing' },
      { label: 'Cost Centers',     labelKey: 'sidebar.nav.costCenters',     route: '/cost-centers',     icon: IconBuildingBank },
      { label: 'Production Costs', labelKey: 'sidebar.nav.productionCosts', route: '/production-costs', icon: IconCoin },
      { label: 'Scrap Records',    labelKey: 'sidebar.nav.scrapRecords',    route: '/scrap-records',    icon: IconChartBar },
      { label: 'Costing Reports',  labelKey: 'sidebar.nav.costingReports',  route: '/costing-reports',  icon: IconChartPie },

      { section: 'Reporting',      sectionKey: 'sidebar.sections.reporting' },
      { label: 'KPIs',           labelKey: 'sidebar.nav.kpis',           route: '/kpis',           icon: IconChartBar },
      { label: 'Reports',        labelKey: 'sidebar.nav.reports',        route: '/reports',        icon: IconReport },
      { label: 'Audit Packages', labelKey: 'sidebar.nav.auditPackages',  route: '/audit-packages', icon: IconFileCertificate },

      { section: 'System',         sectionKey: 'sidebar.sections.system' },
      { label: 'Settings',     labelKey: 'sidebar.nav.settings',     route: '/settings',     icon: IconSettings },
    ];
  }

  private auditorNav(): NavItem[] {
    return [
      { section: 'Audit',     sectionKey: 'sidebar.sections.audit' },
      { label: 'Dashboard',      labelKey: 'sidebar.nav.dashboard',     route: '/auditor-dashboard', icon: IconDashboard },
      { label: 'Audit Log',      labelKey: 'sidebar.nav.auditLog',      route: '/audit-log',         icon: IconHistory },
      { label: 'Audit Packages', labelKey: 'sidebar.nav.auditPackages', route: '/audit-packages',    icon: IconFileCertificate },
      { section: 'Read-only', sectionKey: 'sidebar.sections.readOnly' },
      { label: 'Reports',   labelKey: 'sidebar.nav.reports',  route: '/reports',   icon: IconReport },
      { label: 'KPIs',      labelKey: 'sidebar.nav.kpis',     route: '/kpis',      icon: IconChartBar },
    ];
  }

  private plannerNav(): NavItem[] {
    return [
      { section: 'Planning',     sectionKey: 'sidebar.sections.planning' },
      { label: 'Dashboard',      labelKey: 'sidebar.nav.dashboard',     route: '/dashboard',       icon: IconDashboard },
      { label: 'MPS',            labelKey: 'sidebar.nav.mps',           route: '/mps',             icon: IconCalendarTime },
      { label: 'MRP Runs',       labelKey: 'sidebar.nav.mrpRuns',       route: '/mrp-runs',        icon: IconReload },
      { label: 'Planned Orders', labelKey: 'sidebar.nav.plannedOrders', route: '/planned-orders',  icon: IconListCheck },
      { section: 'Master Data',  sectionKey: 'sidebar.sections.masterData' },
      { label: 'Products',     labelKey: 'sidebar.nav.products',    route: '/products',     icon: IconPackage },
      { label: 'BOMs',         labelKey: 'sidebar.nav.boms',        route: '/boms',         icon: IconBinaryTree },
      { label: 'Routings',     labelKey: 'sidebar.nav.routings',    route: '/routings',     icon: IconRoute },
      { label: 'Work Centers', labelKey: 'sidebar.nav.workCenters', route: '/work-centers', icon: IconBuilding },
    ];
  }

  private supervisorNav(): NavItem[] {
    return [
      { section: 'Floor',     sectionKey: 'sidebar.sections.floor' },
      { label: 'Dashboard',      labelKey: 'sidebar.nav.dashboard',        route: '/supervisor-dashboard', icon: IconDashboard },
      { label: 'Work Orders',    labelKey: 'sidebar.nav.workOrders',       route: '/work-orders',          icon: IconClipboardList },
      { label: 'Operations',     labelKey: 'sidebar.nav.operations',       route: '/work-operations',      icon: IconTool },
      { label: 'Planned Orders', labelKey: 'sidebar.nav.plannedOrders',    route: '/planned-orders',       icon: IconListCheck },
      { label: 'Routings',       labelKey: 'sidebar.nav.routings',         route: '/routings',             icon: IconRoute },
      { section: 'Capacity',  sectionKey: 'sidebar.sections.capacity' },
      { label: 'Work Centers',   labelKey: 'sidebar.nav.workCenters',      route: '/work-centers',         icon: IconBuilding },
      { label: 'Capacity Plan',  labelKey: 'sidebar.nav.capacityPlan',     route: '/resource-allocation',  icon: IconChartLine },
      { section: 'Inventory', sectionKey: 'sidebar.sections.inventory' },
      { label: 'Cycle Counts',   labelKey: 'sidebar.nav.cycleCounts',      route: '/cycle-counts',         icon: IconClipboardData },
      { section: 'Quality',   sectionKey: 'sidebar.sections.quality' },
      { label: 'Inspection Results', labelKey: 'sidebar.nav.inspectionResults', route: '/inspection-results', icon: IconChecklist },
      { label: 'Non-Conformances',   labelKey: 'sidebar.nav.nonConformances',   route: '/non-conformances',   icon: IconAlertTriangle },
    ];
  }

  private operatorNav(): NavItem[] {
    return [
      { section: 'My Work',   sectionKey: 'sidebar.sections.myWork' },
      { label: 'Dashboard',  labelKey: 'sidebar.nav.dashboard',       route: '/operator-dashboard', icon: IconDashboard },
      { label: 'Work Orders',labelKey: 'sidebar.nav.workOrders',      route: '/work-orders',     icon: IconClipboardList },
      { label: 'Operations', labelKey: 'sidebar.nav.operations',      route: '/work-operations', icon: IconTool },
      { section: 'Quality',  sectionKey: 'sidebar.sections.quality' },
      { label: 'Inspections',      labelKey: 'sidebar.nav.inspections',     route: '/inspection-results', icon: IconShieldCheck },
      { label: 'Non-Conformances', labelKey: 'sidebar.nav.nonConformances', route: '/non-conformances',   icon: IconAlertTriangle },
      { section: 'Production', sectionKey: 'sidebar.sections.production' },
      { label: 'Prod. Logs', labelKey: 'sidebar.nav.prodLogs', route: '/production-logs', icon: IconChartLine },
    ];
  }

  private qualityNav(): NavItem[] {
    return [
      { section: 'Inspections',  sectionKey: 'sidebar.sections.inspections' },
      { label: 'Dashboard',        labelKey: 'sidebar.nav.dashboard',        route: '/quality-dashboard',  icon: IconDashboard },
      { label: 'Inspection Plans', labelKey: 'sidebar.nav.inspectionPlans',  route: '/inspection-plans',   icon: IconShieldCheck },
      { label: 'Results',          labelKey: 'sidebar.nav.inspectionResults', route: '/inspection-results', icon: IconChecklist },
      { section: 'Issues',       sectionKey: 'sidebar.sections.issues' },
      { label: 'Non-Conformances', labelKey: 'sidebar.nav.nonConformances',  route: '/non-conformances',   icon: IconAlertTriangle },
      { section: 'Costing',      sectionKey: 'sidebar.sections.costing' },
      { label: 'Scrap Records',    labelKey: 'sidebar.nav.scrapRecords',     route: '/scrap-records',      icon: IconChartBar },
      { section: 'Reporting',    sectionKey: 'sidebar.sections.reporting' },
      { label: 'Reports',          labelKey: 'sidebar.nav.reports',          route: '/reports',            icon: IconReport },
    ];
  }

  private materialNav(): NavItem[] {
    return [
      { section: 'Inventory',   sectionKey: 'sidebar.sections.inventory' },
      { label: 'Dashboard',     labelKey: 'sidebar.nav.dashboard',    route: '/material-dashboard',  icon: IconDashboard },
      { label: 'Inventory',     labelKey: 'sidebar.nav.inventory',    route: '/inventory',           icon: IconPackages },
      { label: 'Locations',     labelKey: 'sidebar.nav.locations',    route: '/locations',           icon: IconMapPin },
      { label: 'Lot Thresholds', labelKey: 'sidebar.nav.lotThresholds', route: '/lot-thresholds',   icon: IconAlertTriangle },
      { section: 'Movements',   sectionKey: 'sidebar.sections.movements' },
      { label: 'Movements',     labelKey: 'sidebar.nav.movements',    route: '/movements',           icon: IconArrowsExchange },
      { label: 'Cycle Counts',  labelKey: 'sidebar.nav.cycleCounts',  route: '/cycle-counts',        icon: IconClipboardData },
    ];
  }

  private maintenanceNav(): NavItem[] {
    return [
      { section: 'Schedule',     sectionKey: 'sidebar.sections.schedule' },
      { label: 'Dashboard',   labelKey: 'sidebar.nav.dashboard',  route: '/maintenance-dashboard', icon: IconDashboard },
      { label: 'Plans',       labelKey: 'sidebar.nav.plans',      route: '/maintenance-plans',  icon: IconCalendar },
      { label: 'Work Orders', labelKey: 'sidebar.nav.workOrders', route: '/maintenance-orders', icon: IconListCheck },
      { section: 'Reliability', sectionKey: 'sidebar.sections.reliability' },
      { label: 'Breakdowns',  labelKey: 'sidebar.nav.breakdowns', route: '/maintenance-orders', icon: IconAlertTriangle },
      { section: 'Capacity',   sectionKey: 'sidebar.sections.capacity' },
      { label: 'Work Centers', labelKey: 'sidebar.nav.workCenters', route: '/work-centers',     icon: IconBuilding },
    ];
  }

  private financeNav(): NavItem[] {
    return [
      { section: 'Costs',    sectionKey: 'sidebar.sections.costs' },
      { label: 'Dashboard',        labelKey: 'sidebar.nav.dashboard',       route: '/finance-dashboard', icon: IconDashboard },
      { label: 'Production Costs', labelKey: 'sidebar.nav.productionCosts', route: '/production-costs', icon: IconCoin },
      { label: 'Scrap Records',    labelKey: 'sidebar.nav.scrapRecords',    route: '/scrap-records',    icon: IconChartBar },
      { label: 'Cost Centers',     labelKey: 'sidebar.nav.costCenters',     route: '/cost-centers',     icon: IconBuildingBank },
      { section: 'Reports',  sectionKey: 'sidebar.sections.reports' },
      { label: 'Costing Reports',  labelKey: 'sidebar.nav.costingReports',  route: '/costing-reports',  icon: IconChartPie },
      { label: 'KPIs',             labelKey: 'sidebar.nav.kpis',            route: '/kpis',             icon: IconChartBar },
      { label: 'Reports',          labelKey: 'sidebar.nav.reports',         route: '/reports',          icon: IconReport },
      { section: 'Inventory', sectionKey: 'sidebar.sections.inventory' },
      { label: 'Inventory',        labelKey: 'sidebar.nav.inventory',       route: '/inventory',        icon: IconPackages },
      { label: 'Movements',        labelKey: 'sidebar.nav.movements',       route: '/movements',        icon: IconArrowsExchange },
    ];
  }
}
