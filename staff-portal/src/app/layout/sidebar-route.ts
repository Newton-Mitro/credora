export type SidebarRouteItem =
  | 'dashboard'
  | 'reports'
  | 'audit'
  | 'organizations'
  | 'branches'
  | 'business-days'
  | 'teller-sessions'
  | 'teller-transfers'
  | 'teller-cash-transactions'
  | 'customers'
  | 'customer-overview'
  | 'membership-applications'
  | 'members'
  | 'share-products'
  | 'share-accounts'
  | 'deposit-products'
  | 'deposit-accounts'
  | 'loan-products'
  | 'loan-applications'
  | 'payments'
  | 'chart-of-accounts'
  | 'journal-vouchers'
  | 'general-ledger'
  | 'trial-balance'
  | 'financial-statements'
  | 'account-balances'
  | 'accounting-periods'
  | 'inventory'
  | 'inventory-suppliers'
  | 'inventory-locations'
  | 'inventory-items'
  | 'inventory-stock'
  | 'inventory-purchase-orders'
  | 'hr'
  | 'hr-employees'
  | 'hr-attendance'
  | 'hr-salary-structures'
  | 'hr-payroll'
  | 'hr-leave'
  | 'notification-delivery'
  | 'staff-invitations'
  | 'staff-roles'
  | 'staff-assignments'
  | 'profile'
  | 'security';

const exactRoutes: Partial<Record<SidebarRouteItem, string>> = {
  dashboard: '/',
  reports: '/reports',
  audit: '/audit',
  'chart-of-accounts': '/accounting/chart-of-accounts',
  'general-ledger': '/accounting/general-ledger',
  'trial-balance': '/accounting/trial-balance',
  'financial-statements': '/accounting/financial-statements',
  'account-balances': '/accounting/account-balances',
  inventory: '/inventory',
  hr: '/hr',
  'hr-attendance': '/hr/attendance',
  'hr-salary-structures': '/hr/salary-structures',
  'hr-payroll': '/hr/payroll',
  'hr-leave': '/hr/leave',
  profile: '/account/profile',
  security: '/account/security',
};

const resourceRoutes: Partial<Record<SidebarRouteItem, string>> = {
  organizations: '/admin/organizations',
  branches: '/branches',
  'business-days': '/branches/business-days',
  'teller-sessions': '/branches/teller-sessions',
  'teller-transfers': '/branches/teller-transfers',
  'teller-cash-transactions': '/branches/teller-cash-transactions',
  customers: '/customers',
  'customer-overview': '/customers/overview',
  'membership-applications': '/membership-applications',
  'share-products': '/share-products',
  'share-accounts': '/share-accounts',
  'deposit-products': '/deposit-products',
  'deposit-accounts': '/deposit-accounts',
  'loan-products': '/loan-products',
  'loan-applications': '/loan-applications',
  payments: '/payments',
  'journal-vouchers': '/accounting/journal-vouchers',
  'accounting-periods': '/accounting/periods',
  'inventory-suppliers': '/inventory/suppliers',
  'inventory-locations': '/inventory/locations',
  'inventory-items': '/inventory/items',
  'inventory-stock': '/inventory/stock',
  'inventory-purchase-orders': '/inventory/purchase-orders',
  'hr-employees': '/hr/employees',
  'notification-delivery': '/notifications/delivery',
};

export function isSidebarRouteActive(item: SidebarRouteItem, path: string): boolean {
  if (item === 'customer-overview') return path === '/customers/overview';
  if (item === 'customers') {
    return path !== '/customers/overview' && matchesResourceRoute(path, '/customers');
  }
  if (item === 'members') {
    return matchesResourceRoute(path, '/members') ||
      /^\/members\/[^/]+\/(?:certificate|card)$/.test(path);
  }

  const exact = exactRoutes[item];
  if (exact) return path === exact;

  const resource = resourceRoutes[item];
  if (resource) {
    if (item === 'branches') {
      return !path.startsWith('/branches/business-days') &&
        !path.startsWith('/branches/teller-') &&
        matchesResourceRoute(path, resource);
    }
    return matchesResourceRoute(path, resource);
  }

  if (item === 'staff-invitations') return path === '/admin/staff-access/invitations';
  if (item === 'staff-roles') return path === '/admin/staff-access/roles' ||
    path === '/admin/staff-access/create';
  if (item === 'staff-assignments') return path === '/admin/staff-access/assignments';
  return false;
}

function matchesResourceRoute(path: string, base: string): boolean {
  return path === base ||
    path === `${base}/index` ||
    path === `${base}/create` ||
    new RegExp(`^${base}/[^/]+(?:/edit)?$`).test(path);
}
