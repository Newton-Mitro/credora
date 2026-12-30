import { AppIconName } from '../shared/app-icon.component';

export interface PageMeta {
  title: string;
  icon: AppIconName;
  createTitle?: string;
  editTitle?: string;
}

const pageMeta: { path: string; meta: PageMeta }[] = [
  { path: '/customers/overview', meta: { title: 'Customer overview', icon: 'chartColumn' } },
  { path: '/customers', meta: { title: 'Customers', icon: 'addressCard', createTitle: 'Create customer' } },
  { path: '/membership-applications', meta: { title: 'Membership applications', icon: 'fileCheck', createTitle: 'New membership application' } },
  { path: '/members', meta: { title: 'Members', icon: 'userCheck' } },
  { path: '/branches/business-days', meta: { title: 'Business days', icon: 'calendar', createTitle: 'Open business day' } },
  { path: '/branches/teller-transfers', meta: { title: 'Cash transfers', icon: 'moneyTransfer' } },
  { path: '/branches/teller-cash-transactions', meta: { title: 'Cash transactions', icon: 'moneyTransfer' } },
  { path: '/branches/teller-sessions', meta: { title: 'Teller sessions', icon: 'moneyTransfer', createTitle: 'Open teller session' } },
  { path: '/branches', meta: { title: 'Branches', icon: 'location', createTitle: 'Create branch', editTitle: 'Edit branch' } },
  { path: '/share-accounts', meta: { title: 'Share accounts', icon: 'wallet' } },
  { path: '/share-products', meta: { title: 'Share products', icon: 'coins', createTitle: 'Create share product', editTitle: 'Edit share product' } },
  { path: '/deposit-products', meta: { title: 'Deposit products', icon: 'piggyBank', createTitle: 'Create deposit product', editTitle: 'Edit deposit product' } },
  { path: '/deposit-accounts', meta: { title: 'Deposit accounts', icon: 'wallet', createTitle: 'Open deposit account' } },
  { path: '/loan-products', meta: { title: 'Loan products', icon: 'moneyWave', createTitle: 'Create loan product', editTitle: 'Edit loan product' } },
  { path: '/loan-applications', meta: { title: 'Loan applications & servicing', icon: 'fileCheck', createTitle: 'Create loan application', editTitle: 'Edit loan application' } },
  { path: '/payments', meta: { title: 'Payments', icon: 'moneyTransfer' } },
  { path: '/accounting/chart-of-accounts', meta: { title: 'Chart of accounts', icon: 'bookOpen' } },
  { path: '/accounting/journal-vouchers', meta: { title: 'Journal vouchers', icon: 'fileCheck', createTitle: 'Create journal voucher', editTitle: 'Edit journal voucher' } },
  { path: '/accounting/general-ledger', meta: { title: 'General ledger', icon: 'chartLine' } },
  { path: '/accounting/trial-balance', meta: { title: 'Trial balance', icon: 'scale' } },
  { path: '/accounting/financial-statements', meta: { title: 'Financial statements', icon: 'chartColumn' } },
  { path: '/accounting/account-balances', meta: { title: 'Account balances', icon: 'wallet' } },
  { path: '/accounting/periods', meta: { title: 'Accounting periods', icon: 'clock', createTitle: 'Create accounting period' } },
  { path: '/inventory/suppliers', meta: { title: 'Suppliers', icon: 'boxes', createTitle: 'Create supplier' } },
  { path: '/inventory/locations', meta: { title: 'Inventory locations', icon: 'location', createTitle: 'Create stock location' } },
  { path: '/inventory/items', meta: { title: 'Inventory items', icon: 'boxes', createTitle: 'Create inventory item' } },
  { path: '/inventory/purchase-orders', meta: { title: 'Purchase orders', icon: 'fileCheck' } },
  { path: '/inventory/stock', meta: { title: 'Stock movements', icon: 'boxes' } },
  { path: '/inventory', meta: { title: 'Inventory & procurement', icon: 'boxes' } },
  { path: '/hr/employees', meta: { title: 'Employees', icon: 'peopleGroup', createTitle: 'Create employee' } },
  { path: '/hr/attendance', meta: { title: 'Attendance', icon: 'calendar' } },
  { path: '/hr/salary-structures', meta: { title: 'Salary structures', icon: 'moneyTransfer' } },
  { path: '/hr/payroll', meta: { title: 'Payroll', icon: 'moneyTransfer' } },
  { path: '/hr/leave', meta: { title: 'Employee leave', icon: 'calendar' } },
  { path: '/hr', meta: { title: 'HR & payroll', icon: 'peopleGroup' } },
  { path: '/notifications/delivery', meta: { title: 'Delivery log', icon: 'bell', createTitle: 'Queue notification' } },
  { path: '/reports', meta: { title: 'Reports', icon: 'chartColumn' } },
  { path: '/audit', meta: { title: 'Audit log', icon: 'clock' } },
  { path: '/account/profile', meta: { title: 'My profile', icon: 'addressCard' } },
  { path: '/account/security', meta: { title: 'Security', icon: 'lock' } },
  { path: '/admin/organizations', meta: { title: 'Organizations', icon: 'building', createTitle: 'Create organization' } },
  { path: '/admin/staff-access/invitations', meta: { title: 'Staff invitations', icon: 'users' } },
  { path: '/admin/staff-access/roles', meta: { title: 'Staff roles', icon: 'users' } },
  { path: '/admin/staff-access/assignments', meta: { title: 'Staff assignments', icon: 'users' } },
  { path: '/admin/staff-access', meta: { title: 'Staff & access', icon: 'users', createTitle: 'Create role' } },
  { path: '/admin/invitations', meta: { title: 'Staff & access', icon: 'users' } },
];

export function resolvePageMeta(route: string, isPlatformAdministrator: boolean): PageMeta {
  const match = pageMeta.find((item) => route.startsWith(item.path));
  const base = match?.meta ?? { title: 'Dashboard', icon: 'house' as AppIconName };
  if (route === '/customers/overview') return base;
  const isCustomerProfile = /^\/customers\/[^/]+(?:\/edit)?$/.test(route);
  const isLoanApplicationDetail = /^\/loan-applications\/[^/]+$/.test(route) &&
    route !== '/loan-applications/index' &&
    route !== '/loan-applications/create';
  if (/^\/members\/[^/]+\/certificate$/.test(route)) {
    return { ...base, title: 'Membership certificate' };
  }
  if (/^\/members\/[^/]+\/card$/.test(route)) {
    return { ...base, title: 'Membership card' };
  }

  if (route.endsWith('/create')) {
    return { ...base, title: base.createTitle ?? 'Create' };
  }
  if (isCustomerProfile) return { ...base, title: 'Customer profile' };
  if (isLoanApplicationDetail) return { ...base, title: 'Loan application detail' };
  if (route.endsWith('/edit')) return { ...base, title: base.editTitle ?? 'Edit' };
  if (route === '/admin/staff-access/invitations' && isPlatformAdministrator) {
    return { ...base, title: 'Invite organization owner' };
  }
  return base;
}
