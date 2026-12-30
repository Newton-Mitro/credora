import { Routes } from '@angular/router';
import { AdminShellComponent } from '../layout/admin-shell.component';
import { authGuard, guestGuard } from '../auth/auth.guard';
import { LoginPageComponent } from '../auth/login-page.component';
import { ConfirmEmailChangePageComponent } from '../auth/confirm-email-change-page.component';
import { CustomerIndexPageComponent } from '../customers/customer-index-page.component';
import { CustomerCreatePageComponent } from '../customers/customer-create-page.component';
import { CustomerProfilePageComponent } from '../customers/customer-profile-page.component';
import { DashboardPageComponent } from '../dashboard/dashboard-page.component';
import { AcceptInvitationPageComponent } from '../invitations/accept-invitation-page.component';
import { MembershipApplicationCreatePageComponent } from '../memberships/membership-application-create-page.component';
import { MembershipApplicationsPageComponent } from '../memberships/membership-applications-page.component';
import { BranchCreatePageComponent } from '../branches/branch-create-page.component';
import { BranchesPageComponent } from '../branches/branches-page.component';
import { OrganizationCreatePageComponent } from '../administration/organization-create-page.component';
import { OrganizationsPageComponent } from '../administration/organizations-page.component';
import { RoleCreatePageComponent } from '../administration/role-create-page.component';
import { StaffAccessPageComponent } from '../administration/staff-access-page.component';

export const routes: Routes = [
  { path: 'login', component: LoginPageComponent, canActivate: [guestGuard] },
  { path: 'accept-invitation', component: AcceptInvitationPageComponent },
  { path: 'confirm-email-change', component: ConfirmEmailChangePageComponent },
  {
    path: '',
    component: AdminShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', component: DashboardPageComponent },
      {
        path: 'reports',
        loadComponent: () => import('../reports/reports-page.component')
          .then((component) => component.ReportsPageComponent),
      },
      {
        path: 'audit',
        loadComponent: () => import('../audit/audit-page.component')
          .then((component) => component.AuditPageComponent),
      },
      {
        path: 'account/profile',
        loadComponent: () => import('../auth/account-profile-page.component')
          .then((component) => component.AccountProfilePageComponent),
      },
      {
        path: 'account/security',
        loadComponent: () => import('../auth/mfa-security-page.component')
          .then((component) => component.MfaSecurityPageComponent),
      },
      {
        path: 'customers',
        children: [
          { path: '', redirectTo: 'index', pathMatch: 'full' },
          { path: 'index', component: CustomerIndexPageComponent },
          { path: 'create', component: CustomerCreatePageComponent },
          {
            path: 'overview',
            loadComponent: () => import('../customers/customer-financial-overview-page.component')
              .then((component) => component.CustomerFinancialOverviewPageComponent),
          },
          { path: ':id', component: CustomerProfilePageComponent },
          { path: ':id/edit', component: CustomerProfilePageComponent },
        ],
      },
      {
        path: 'membership-applications',
        children: [
          { path: '', redirectTo: 'index', pathMatch: 'full' },
          { path: 'index', component: MembershipApplicationsPageComponent },
          { path: 'create', component: MembershipApplicationCreatePageComponent },
          { path: ':id', component: MembershipApplicationsPageComponent },
          { path: ':id/edit', component: MembershipApplicationsPageComponent },
        ],
      },
      {
        path: 'members',
        children: [
          { path: '', redirectTo: 'index', pathMatch: 'full' },
          {
            path: 'index',
            loadComponent: () => import('../memberships/members-page.component')
              .then((component) => component.MembersPageComponent),
          },
          {
            path: 'create',
            loadComponent: () => import('../memberships/members-page.component')
              .then((component) => component.MembersPageComponent),
          },
          {
            path: ':id/certificate',
            loadComponent: () => import('../memberships/member-certificate-page.component')
              .then((component) => component.MemberCertificatePageComponent),
          },
          {
            path: ':id/card',
            loadComponent: () => import('../memberships/member-certificate-page.component')
              .then((component) => component.MemberCertificatePageComponent),
          },
          {
            path: ':id',
            loadComponent: () => import('../memberships/members-page.component')
              .then((component) => component.MembersPageComponent),
          },
          {
            path: ':id/edit',
            loadComponent: () => import('../memberships/members-page.component')
              .then((component) => component.MembersPageComponent),
          },
        ],
      },
      {
        path: 'branches',
        children: [
          { path: '', redirectTo: 'index', pathMatch: 'full' },
          {
            path: 'business-days',
            children: [
              {
                path: '',
                pathMatch: 'full',
                loadComponent: () => import('../branches/branch-business-days-page.component')
                  .then((component) => component.BranchBusinessDaysPageComponent),
              },
              {
                path: 'create',
                loadComponent: () => import('../branches/branch-business-day-open-page.component')
                  .then((component) => component.BranchBusinessDayOpenPageComponent),
              },
            ],
          },
          {
            path: 'teller-sessions',
            children: [
              {
                path: '',
                pathMatch: 'full',
                loadComponent: () => import('../branches/teller-sessions-page.component')
                  .then((component) => component.TellerSessionsPageComponent),
                data: { operation: 'sessions' },
              },
              {
                path: 'create',
                loadComponent: () => import('../branches/teller-session-open-page.component')
                  .then((component) => component.TellerSessionOpenPageComponent),
              },
            ],
          },
          {
            path: 'teller-transfers',
            children: [
              { path: '', pathMatch: 'full', redirectTo: 'index' },
              {
                path: 'index',
                loadComponent: () => import('../branches/teller-transfers-page.component')
                  .then((component) => component.TellerTransfersPageComponent),
                data: { operation: 'transfers' },
              },
              {
                path: 'create',
                loadComponent: () => import('../branches/teller-transfer-create-page.component')
                  .then((component) => component.TellerTransferCreatePageComponent),
                data: { operation: 'transfers', operationPage: 'create' },
              },
            ],
          },
          {
            path: 'teller-cash-transactions',
            children: [
              { path: '', pathMatch: 'full', redirectTo: 'index' },
              {
                path: 'index',
                loadComponent: () => import('../branches/teller-cash-transactions-page.component')
                  .then((component) => component.TellerCashTransactionsPageComponent),
                data: { operation: 'cash-transactions', operationPage: 'index' },
              },
              {
                path: 'create',
                loadComponent: () => import('../branches/teller-cash-transaction-create-page.component')
                  .then((component) => component.TellerCashTransactionCreatePageComponent),
                data: { operation: 'cash-transactions', operationPage: 'create' },
              },
            ],
          },
          { path: 'index', component: BranchesPageComponent },
          { path: 'create', component: BranchCreatePageComponent },
          { path: ':id', component: BranchesPageComponent },
          {
            path: ':id/edit',
            loadComponent: () => import('../branches/branch-edit-page.component')
              .then((component) => component.BranchEditPageComponent),
          },
        ],
      },
      {
        path: 'share-accounts',
        children: [
          { path: '', redirectTo: 'index', pathMatch: 'full' },
          {
            path: 'index',
            loadComponent: () => import('../shares/share-accounts-page.component')
              .then((component) => component.ShareAccountsPageComponent),
          },
        ],
      },
      {
        path: 'share-products',
        children: [
          { path: '', redirectTo: 'index', pathMatch: 'full' },
          {
            path: 'index',
            loadComponent: () => import('../shares/share-products-page.component')
              .then((component) => component.ShareProductsPageComponent),
          },
          {
            path: 'create',
            loadComponent: () => import('../shares/share-product-create-page.component')
              .then((component) => component.ShareProductCreatePageComponent),
          },
          {
            path: ':id',
            loadComponent: () => import('../shares/share-products-page.component')
              .then((component) => component.ShareProductsPageComponent),
          },
          {
            path: ':id/edit',
            loadComponent: () => import('../shares/share-product-edit-page.component')
              .then((component) => component.ShareProductEditPageComponent),
          },
        ],
      },
      {
        path: 'deposit-products',
        children: [
          { path: '', redirectTo: 'index', pathMatch: 'full' },
          {
            path: 'index',
            loadComponent: () => import('../deposits/deposit-products-page.component')
              .then((component) => component.DepositProductsPageComponent),
          },
          {
            path: 'create',
            loadComponent: () => import('../deposits/deposit-product-create-page.component')
              .then((component) => component.DepositProductCreatePageComponent),
          },
          {
            path: ':id',
            loadComponent: () => import('../deposits/deposit-products-page.component')
              .then((component) => component.DepositProductsPageComponent),
          },
          {
            path: ':id/edit',
            loadComponent: () => import('../deposits/deposit-product-edit-page.component')
              .then((component) => component.DepositProductEditPageComponent),
          },
        ],
      },
      {
        path: 'deposit-accounts',
        children: [
          { path: '', redirectTo: 'index', pathMatch: 'full' },
          {
            path: 'index',
            loadComponent: () => import('../deposits/deposit-accounts-page.component')
              .then((component) => component.DepositAccountsPageComponent),
          },
          {
            path: 'create',
            loadComponent: () => import('../deposits/deposit-account-create-page.component')
              .then((component) => component.DepositAccountCreatePageComponent),
          },
        ],
      },
      {
        path: 'loan-products',
        children: [
          { path: '', redirectTo: 'index', pathMatch: 'full' },
          {
            path: 'index',
            loadComponent: () => import('../loans/loan-products-page.component')
              .then((component) => component.LoanProductsPageComponent),
          },
          {
            path: 'create',
            loadComponent: () => import('../loans/loan-product-create-page.component')
              .then((component) => component.LoanProductCreatePageComponent),
          },
          {
            path: ':id',
            loadComponent: () => import('../loans/loan-products-page.component')
              .then((component) => component.LoanProductsPageComponent),
          },
          {
            path: ':id/edit',
            loadComponent: () => import('../loans/loan-product-edit-page.component')
              .then((component) => component.LoanProductEditPageComponent),
          },
        ],
      },
      {
        path: 'loan-applications',
        children: [
          { path: '', redirectTo: 'index', pathMatch: 'full' },
          {
            path: 'index',
            loadComponent: () => import('../loans/loan-applications-page.component')
              .then((component) => component.LoanApplicationsPageComponent),
          },
          {
            path: 'create',
            loadComponent: () => import('../loans/loan-application-create-page.component')
              .then((component) => component.LoanApplicationCreatePageComponent),
          },
          {
            path: ':id',
            loadComponent: () => import('../loans/loan-applications-page.component')
              .then((component) => component.LoanApplicationsPageComponent),
            data: { view: 'detail' },
          },
          {
            path: ':id/edit',
            loadComponent: () => import('../loans/loan-application-edit-page.component')
              .then((component) => component.LoanApplicationEditPageComponent),
          },
        ],
      },
      {
        path: 'payments',
        children: [
          { path: '', redirectTo: 'index', pathMatch: 'full' },
          {
            path: 'index',
            loadComponent: () => import('../payments/payments-page.component')
              .then((component) => component.PaymentsPageComponent),
          },
        ],
      },
      {
        path: 'accounting/chart-of-accounts',
        loadComponent: () => import('../accounting/chart-of-accounts-page.component')
          .then((component) => component.ChartOfAccountsPageComponent),
      },
      {
        path: 'accounting/journal-vouchers',
        children: [
          {
            path: '',
            pathMatch: 'full',
            loadComponent: () => import('../accounting/journal-vouchers-page.component')
              .then((component) => component.JournalVouchersPageComponent),
          },
          {
            path: 'create',
            loadComponent: () => import('../accounting/journal-voucher-form-page.component')
              .then((component) => component.JournalVoucherFormPageComponent),
          },
          {
            path: ':id/edit',
            loadComponent: () => import('../accounting/journal-voucher-form-page.component')
              .then((component) => component.JournalVoucherFormPageComponent),
          },
        ],
      },
      {
        path: 'accounting/general-ledger',
        loadComponent: () => import('../accounting/general-ledger-page.component')
          .then((component) => component.GeneralLedgerPageComponent),
      },
      {
        path: 'accounting/trial-balance',
        loadComponent: () => import('../accounting/trial-balance-page.component')
          .then((component) => component.TrialBalancePageComponent),
      },
      {
        path: 'accounting/financial-statements',
        loadComponent: () => import('../accounting/financial-statements-page.component')
          .then((component) => component.FinancialStatementsPageComponent),
      },
      {
        path: 'accounting/account-balances',
        loadComponent: () => import('../accounting/account-balances-page.component')
          .then((component) => component.AccountBalancesPageComponent),
      },
      {
        path: 'accounting/periods',
        children: [
          {
            path: '',
            pathMatch: 'full',
            loadComponent: () => import('../accounting/accounting-periods-page.component')
              .then((component) => component.AccountingPeriodsPageComponent),
          },
          {
            path: 'create',
            loadComponent: () => import('../accounting/accounting-period-create-page.component')
              .then((component) => component.AccountingPeriodCreatePageComponent),
          },
        ],
      },
      {
        path: 'inventory',
        children: [
          { path: '', redirectTo: 'items', pathMatch: 'full' },
          {
            path: 'stock',
            loadComponent: () => import('../inventory/inventory-stock-page.component')
              .then((component) => component.InventoryStockPageComponent),
          },
          {
            path: 'purchase-orders',
            loadComponent: () => import('../inventory/inventory-purchase-orders-page.component')
              .then((component) => component.InventoryPurchaseOrdersPageComponent),
          },
          {
            path: 'suppliers',
            children: [
              {
                path: '',
                pathMatch: 'full',
                loadComponent: () => import('../inventory/inventory-page.component')
                  .then((component) => component.InventoryPageComponent),
                data: { section: 'suppliers' },
              },
              {
                path: 'create',
                loadComponent: () => import('../inventory/supplier-create-page.component')
                  .then((component) => component.SupplierCreatePageComponent),
              },
            ],
          },
          {
            path: 'locations',
            children: [
              {
                path: '',
                pathMatch: 'full',
                loadComponent: () => import('../inventory/inventory-page.component')
                  .then((component) => component.InventoryPageComponent),
                data: { section: 'locations' },
              },
              {
                path: 'create',
                loadComponent: () => import('../inventory/location-create-page.component')
                  .then((component) => component.LocationCreatePageComponent),
              },
            ],
          },
          {
            path: 'items',
            children: [
              {
                path: '',
                pathMatch: 'full',
                loadComponent: () => import('../inventory/inventory-page.component')
                  .then((component) => component.InventoryPageComponent),
                data: { section: 'items' },
              },
              {
                path: 'create',
                loadComponent: () => import('../inventory/item-create-page.component')
                  .then((component) => component.ItemCreatePageComponent),
              },
            ],
          },
        ],
      },
      {
        path: 'hr',
        children: [
          { path: '', redirectTo: 'employees', pathMatch: 'full' },
          {
            path: 'employees',
            children: [
              {
                path: '',
                pathMatch: 'full',
                loadComponent: () => import('../hr/hr-page.component')
                  .then((component) => component.HrPageComponent),
                data: { section: 'employees' },
              },
              {
                path: 'create',
                loadComponent: () => import('../hr/employee-create-page.component')
                  .then((component) => component.EmployeeCreatePageComponent),
              },
            ],
          },
          {
            path: 'attendance',
            loadComponent: () => import('../hr/hr-page.component')
              .then((component) => component.HrPageComponent),
            data: { section: 'attendance' },
          },
          {
            path: 'salary-structures',
            loadComponent: () => import('../hr/hr-page.component')
              .then((component) => component.HrPageComponent),
            data: { section: 'salary-structures' },
          },
          {
            path: 'payroll',
            loadComponent: () => import('../hr/hr-page.component')
              .then((component) => component.HrPageComponent),
            data: { section: 'payroll' },
          },
          {
            path: 'leave',
            loadComponent: () => import('../hr/employee-leave-page.component')
              .then((component) => component.EmployeeLeavePageComponent),
          },
        ],
      },
      {
        path: 'notifications',
        children: [
          { path: '', redirectTo: 'delivery', pathMatch: 'full' },
          {
            path: 'templates',
            children: [
              {
                path: '',
                pathMatch: 'full',
                redirectTo: '/notifications/delivery',
              },
              {
                path: 'create',
                pathMatch: 'full',
                redirectTo: '/notifications/delivery',
              },
            ],
          },
          {
            path: 'delivery',
            children: [
              {
                path: '',
                pathMatch: 'full',
                loadComponent: () => import('../notifications/notifications-page.component')
                  .then((component) => component.NotificationsPageComponent),
              },
              {
                path: 'create',
                loadComponent: () => import('../notifications/notification-enqueue-page.component')
                  .then((component) => component.NotificationEnqueuePageComponent),
              },
            ],
          },
        ],
      },
      {
        path: 'admin/organizations',
        children: [
          { path: '', redirectTo: 'index', pathMatch: 'full' },
          { path: 'index', component: OrganizationsPageComponent },
          { path: 'create', component: OrganizationCreatePageComponent },
          { path: ':id', component: OrganizationsPageComponent },
          { path: ':id/edit', component: OrganizationsPageComponent },
        ],
      },
      {
        path: 'admin/staff-access',
        children: [
          { path: '', redirectTo: 'invitations', pathMatch: 'full' },
          { path: 'index', redirectTo: 'invitations', pathMatch: 'full' },
          { path: 'invitations', component: StaffAccessPageComponent, data: { section: 'invitations' } },
          { path: 'roles', component: StaffAccessPageComponent, data: { section: 'roles' } },
          { path: 'role-assignments', redirectTo: 'assignments', pathMatch: 'full' },
          { path: 'assignments', component: StaffAccessPageComponent, data: { section: 'assignments' } },
          { path: 'create', component: RoleCreatePageComponent, data: { section: 'roles' } },
          { path: ':id', component: StaffAccessPageComponent, data: { section: 'roles' } },
          { path: ':id/edit', component: StaffAccessPageComponent, data: { section: 'roles' } },
        ],
      },
      { path: 'admin/invitations', redirectTo: 'admin/staff-access/invitations', pathMatch: 'full' },
    ],
  },
  { path: '**', redirectTo: '' },
];
