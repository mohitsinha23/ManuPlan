// ── Environment Config ───────────────────────────────────────
// Frontend environment — all routes go through Gateway:5000

export const environment = {
  production: false,
  // Base URL for all API calls; the gateway proxies to individual microservices
  apiBase: 'http://localhost:5000/manuplan',

  /* Per-microservice base URLs — import environment.api.X in services */
  api: {
    iam:         'http://localhost:5000/manuplan/iam',
    products:    'http://localhost:5000/manuplan/products',
    boms:        'http://localhost:5000/manuplan/boms',
    routings:    'http://localhost:5000/manuplan/routings',
    planning:    'http://localhost:5000/manuplan/planning',
    work:        'http://localhost:5000/manuplan/workexecution',
    inventory:   'http://localhost:5000/manuplan/inventory',
    maintenance: 'http://localhost:5000/manuplan/maintenance',
    capacity:    'http://localhost:5000/manuplan/capacity',
    quality:     'http://localhost:5000/manuplan/quality',
    costing:       'http://localhost:5000/manuplan/costing',
    reporting:     'http://localhost:5000/manuplan/reporting',
    notifications: 'http://localhost:5000/manuplan/notifications',
    tasks:         'http://localhost:5000/manuplan/tasks',
    stockAlerts:   'http://localhost:5000/api/v1/stock-alerts',
    lotThresholds: 'http://localhost:5000/api/v1/lot-thresholds',
  },

  // ── Notification ─────────────────────────────────────────────
  // Notification polling config and endpoint path fragments
  Notification:{
      setTime:2_000,       // polling interval in milliseconds
      read: 'Read',
      readall: '/read-all',
      unread:'/my/unread-count',
      readurl:'/read',
      my:'/my',
  },

  // ── JWT Claims ───────────────────────────────────────────────
  // Standard WS-Federation claim URIs used by the backend JWT
  claims:{
    userId:   'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier',
    email:    'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress',
    role:     'http://schemas.microsoft.com/ws/2008/06/identity/claims/role',
  },

  // ── Auth Constants ───────────────────────────────────────────
  // Auth flow constants — localStorage key and OTP/login step identifiers
  constForAuth:{
    key: 'manuplan.user',       // localStorage key where the session is stored
    otpSent : 'OTP_SENT',       // token value returned when server wants a second factor
    otpRequired : 'otp_required',
    success : 'success',

    // Role-based landing pages after login
    dashboard : '/dashboard',
    planner: '/planner-dashboard',
    supervisor: '/supervisor-dashboard',
    operator: '/operator-dashboard',
    quality: '/quality-dashboard',
    finance: '/finance-dashboard',
    auditor: '/auditor-dashboard',
    maintenance: '/maintenance-dashboard',
    material: '/material-dashboard',
    login: '/login',
  },

  // ── Roles ────────────────────────────────────────────────────
  Roles:
  {
    Admin: 'Admin',
    Planner: 'Planner',
    Supervisor: 'Supervisor',
    Operator: 'Operator',
    Quality: 'Quality',
    Finance: 'Finance',
    Auditor: 'Auditor',
    Maintenance: 'Maintenance',
    Material: 'Material',
    Buyer: 'Buyer',
  },

  // ── IAM Service Constants ────────────────────────────────────
  iamService:
  {
    success: 'success',
    danger: 'danger',
    info: 'info',
    warning: 'warning',
    all:'/users/all',
    status:'/users/status',
    role:'/users/role',
    delete:'/users/delete',
    post:'/users/post',
    update:'/users/update',
    adminResetPassword:'/users/admin-reset-password',
    auditlogs:'/auditlogs/all',

    active: 'Active',
    suspended: 'Suspended',
    purple: 'purple',
    green: 'green',
    red: 'red',
    yellow: 'yellow',
    gray: 'gray',
    str: 'string',
    justnow: 'just now',
  } as const, // as const freezes all values as literal types

  // ── Work Execution Constants ─────────────────────────────────
  workExecution:
  {
    inprogress: 'inprogress',
    onhold: 'onhold',
    completed:'completed',
    cancelled:'cancelled',
    start: 'Start',
    stop: 'Stop',
    output: 'Output',
    quality:'Quality',
    getAll: '/WorkOrder/GetAll',
    warning: '[WorkExecutionService] WorkOrder/GetAll →',
    updateStatus: '/WorkOrder/UpdateStatus',
    opStatus: '/WorkOperation/UpdateStatus',
    create: '/WorkOrder/Create',
    plannedOrder: '/PlannedOrder/GetAll',
    wo: 'wo',
    str:'string',
    ll:'log',
    op:'op',
    open:'open',
    release:'release',
    num : 'number',
    finished: 'Finished',
    component: 'Component',
    raw: 'Raw',
    prod:'[WorkExecutionService] Products/GetAll →',
    operationCreate:'/WorkOperation/Create',
    workCenter: '/WorkCenter/GetAll',
    active: 'Active',
    workCenterGetAll: '[WorkExecutionService] WorkCenter/GetAll →',
    HoldByWorkCenter: '/WorkOperation/HoldByWorkCenter',
    productionLogs: '/ProductionLog/Create',
    ops:'[WorkExecutionService] WorkOrder/GetAll (ops) →',
    getByWorkOrder:'/ProductionLog/GetByWorkOrder',
    log:'[WorkExecutionService] ProductionLog fetch →',
    draft: 'Draft',
    released: 'Released',
    completedStatus: 'Completed',
    cancelledStatus: 'Cancelled',
    inProgressStatus: 'In Progress',
    onHoldStatus: 'On Hold',
    pending: 'Pending',
    enus: 'en-US',
    short: 'short',
    numeric: 'numeric',
    numer:'numeric'

  },

  // ── Task Constants ───────────────────────────────────────────
  tasks:{
    pending: 'Pending',
    inProgress:  'InProgress',
    completed:   'Completed',
    cancelled:   'Cancelled',
    low: 'Low',
    medium: 'Medium',
    high: 'High',
    critical: 'Critical',
    pendingCount: '/my/pending-count',
    cancel: '/cancel',
    start: '/start',
    complete: '/complete',
  },

  // ── Theme Constants ──────────────────────────────────────────
  themes:
  {
    dark: 'dark',
    light: 'light',
    // localStorage key used to persist the user's selected theme
    key: 'manuplan.theme',

  }
};
