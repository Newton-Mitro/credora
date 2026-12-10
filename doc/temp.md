Organizational rules
Entity Responsibility
Credora Central software platform
Organization Independent co-operative credit union (company)
Branch Branch belonging to an organization
Department Internal organizational department
Service Center Customer service location
Customer Individual or organization receiving services
Member Approved co-operative member
User Employee or system operator

Important business rule:

Customer and Member should be separate concepts.

- A customer can register and use eligible services without being a member.
- A customer becomes a member through the membership application and approval process.
- Membership activation requires the applicable membership requirements, including share subscription.
- A member can have multiple financial accounts.
- One organization must never access another organization's customers, members, accounts, or financial records.
  The system will use a shared application and database with organization-level data separation, not a separate tenant/workspace layer.

2. Functional modules
   I recommend organizing Credora into 17 major functional modules.
   Module 01 – Organization & Administration
   Manage all participating co-operative credit union organizations.

Features

- Organization registration and configuration.
- Organization profile, logo, address, contact information.
- Registration and licensing information.
- Branch management.
- Departments and designations.
- Service center management.
- Fiscal year configuration.
- Business day and holiday management.
- Organization-specific settings.
- Organization-specific currency and accounting configuration.
- Organization activation, suspension, and deactivation.
  Example: Credora can manage 10 independent credit unions, each with 20 branches.
  Module 02 – User, Role & Access Management
  Centralized authentication with organization and branch-level permissions.

Features

- User registration and management.
- Employee-user association.
- Role and permission management.
- Organization-level access.
- Branch-level access.
- Multiple organization access for authorized users.
- Permission-based navigation.
- MFA and password policies.
- Login history and session management.
- Account locking and access expiration.
  Example roles:
- Super Administrator
- Organization Administrator
- Branch Manager
- Accountant
- Cashier / Teller
- Loan Officer
- Member Service Officer
- Auditor
  A user may access one or multiple organizations, but only within explicitly assigned permissions.
  Module 03 – Customer Management
  Manage people and organizations before or independently of membership.

Features

- Individual customer registration.
- Organization customer registration.
- Customer profile and contact details.
- NID, passport and identification information.
- Present and permanent addresses.
- Customer photograph and documents.
- Nominee and family information.
- Introducer information.
- Customer verification and KYC.
- Customer approval.
- Customer status management.
- Customer activity history.
- Duplicate customer detection.
  Customer types:
- Individual
- Organization / Corporate
  Module 04 – Membership Management
  Manage the complete co-operative membership lifecycle.

Features

- Membership application.
- Membership number generation.
- Membership eligibility verification.
- Membership approval workflow.
- Share subscription requirements.
- Member registration and activation.
- Membership certificate.
- Member categories and classifications.
- Member nominee management.
- Member family relationships.
- Member introducers.
- Member KYC and document verification.
- Membership suspension and cancellation.
- Member transfer between branches.
- Member resignation and termination.
- Member history and statements.
  Important: A customer should not automatically become a member merely because they open a savings account. Membership activation should follow the organization's approved membership and share-subscription rules.
  Module 05 – Share Management
  Manage co-operative share capital.

Features

- Share product configuration.
- Share classes and denominations.
- Share purchase.
- Additional share purchase.
- Share transfer.
- Share redemption.
- Share certificate generation.
- Shareholder register.
- Share dividend calculation.
- Dividend distribution.
- Share transaction history.
- Share capital reports.
  Example products:
- Ordinary Share
- General Share
- Institutional Share
  Module 06 – Deposit & Savings Management
  Manage member and eligible customer deposit products.

Features

- Savings account opening.
- Fixed deposit.
- Recurring deposit.
- Monthly savings schemes.
- Double deposit scheme.
- Monthly installment configuration.
- Deposit collection.
- Deposit withdrawal.
- Interest calculation.
- Interest posting.
- Premature encashment.
- Account maturity management.
- Account renewal.
- Account dormancy.
- Account freezing and closing.
- Deposit statements.
  Example products:
  Product Type
  General Savings Savings
  Bee Savers Savings
  Smart Savers Savings
  STD Special Deposit
  Fixed Deposit Term Deposit
  Double Deposit Term Deposit
  Monthly Savings Recurring Deposit

Module 07 – Loan & Credit Management
Manage loan applications, disbursements, repayments, and outstanding balances.

Features

- Loan product configuration.
- Loan application.
- Eligibility assessment.
- Loan application approval.
- Guarantor and surety management.
- Loan security and collateral.
- Loan sanction.
- Loan disbursement.
- Installment schedule generation.
- Principal and interest calculation.
- Loan repayment.
- Partial and additional payments.
- Advance installment.
- Late payment penalties.
- Overdue management.
- Loan restructuring.
- Loan rescheduling.
- Loan settlement.
- Loan write-off.
- Loan recovery.
- Loan statements.
  Loan categories:
- General Loan
- Personal Loan
- SME Loan
- Education Loan
- Emergency Loan
- Business Loan
  Module 08 – Branch & Teller Operations
  Handle daily financial transactions at each branch.

Features

- Branch opening and closing.
- Branch business-day management.
- Teller registration.
- Teller session management.
- Cash opening balance.
- Cash deposit and withdrawal.
- Cash transfer between tellers.
- Vault management.
- Cash-in and cash-out.
- Cash reconciliation.
- Teller closing balance.
- Cash shortage and excess reporting.
- Branch transaction approval.
- Inter-branch cash transfer.
  Module 09 – Accounting & General Ledger
  This is one of the most critical modules. Every financial transaction must be connected to the accounting system.

Features

- Chart of accounts.
- Account groups.
- General ledger.
- Journal vouchers.
- Cash book.
- Bank book.
- Payment vouchers.
- Receipt vouchers.
- Contra vouchers.
- Adjustment vouchers.
- Accounts payable.
- Accounts receivable.
- Income and expense management.
- Bank reconciliation.
- Trial balance.
- Profit and loss statement.
- Balance sheet.
- Cash flow statement.
- Fiscal year closing.
- Period closing.
- Accounting audit trail.
  Core accounting rule: Every posted financial transaction must generate balanced double-entry accounting records.
  Module 10 – Treasury & Cash Management
  Manage the organization's overall cash and bank positions.

Features

- Cash-on-hand monitoring.
- Bank account management.
- Bank deposits and withdrawals.
- Inter-branch fund transfers.
- Bank reconciliation.
- Treasury opening and closing.
- Cash position reporting.
- Liquidity management.
- Cash forecasting.
- Bank charges and interest.
- Treasury approval workflows.
  Module 11 – Payment & Collection Management
  Centralize all financial collection and disbursement channels.

Features

- Cash payments.
- Bank transfers.
- Cheque payments.
- Mobile financial services.
- Online payment gateways.
- Member installment collection.
- Deposit collection.
- Loan repayment collection.
- Payment reconciliation.
- Refund processing.
- Transaction verification.
- Payment gateway callback handling.
  Module 12 – Inventory & Procurement
  Manage organizational assets, inventory, and purchasing.

Features

- Product and item categories.
- Inventory locations.
- Stock management.
- Stock transfers between branches.
- Purchase requisitions.
- Purchase orders.
- Supplier management.
- Goods receiving.
- Purchase invoices.
- Stock adjustments.
- Inventory valuation.
- Fixed asset registration.
- Asset depreciation.
- Asset assignment and disposal.
  Module 13 – HR & Payroll Management
  Manage employees and organizational workforce.

Features

- Employee registration.
- Employee profiles.
- Department and designation.
- Branch assignments.
- Attendance.
- Leave management.
- Salary structure.
- Payroll processing.
- Allowances and deductions.
- Bonuses.
- Employee loans.
- Provident fund.
- Employee separation.
- Payroll accounting integration.
  Module 14 – Reports & Analytics
  Provide operational and financial visibility.

Features

- Organization dashboard.
- Branch dashboard.
- Customer reports.
- Member reports.
- Share capital reports.
- Deposit reports.
- Loan portfolio reports.
- Loan overdue reports.
- Daily collection reports.
- Teller cash reports.
- Branch cash reports.
- General ledger reports.
- Trial balance.
- Profit and loss.
- Balance sheet.
- Cash flow.
- Employee reports.
- Audit reports.
- Custom report builder.
- Excel, PDF and CSV exports.
  Module 15 – Digital Banking & Member Portal
  Provide self-service facilities to members and eligible customers.

Features

- Member web portal.
- Customer registration.
- Mobile application.
- Account balance inquiry.
- Account statements.
- Deposit history.
- Loan information.
- Loan installment status.
- Online fund transfer.
- Online deposit collection.
- Payment history.
- Service requests.
- Digital notifications.
- Secure login and MFA.
  Module 16 – Notification & Communication
  Centralized communication system.

Features

- SMS notifications.
- Email notifications.
- Push notifications.
- Transaction notifications.
- Loan installment reminders.
- Deposit maturity reminders.
- Payment confirmation.
- Membership approval notifications.
- Password reset notifications.
- Bulk notifications.
- Notification templates.
- Notification delivery logs.
  Module 17 – System Configuration, Audit & Compliance
  Provide operational control, security, and regulatory oversight.

Features

- Organization-specific configuration.
- Transaction approval workflows.
- Maker-checker authorization.
- Audit logs.
- Financial activity logs.
- Login and access history.
- Document management.
- Data backup monitoring.
- System activity monitoring.
- Regulatory report configuration.
- Data export controls.
- API access management.
- Security policies.
- Transaction limits.

3. Important business workflows
   These workflows should be designed before implementing individual screens.
   A. Customer to Member workflow
   Customer Registration

Create individual or organization profile

KYC Verification

Identity and document verification

Membership Application

Apply for co-operative membership

Share Subscription

Fulfill required share conditions

Membership Approval

Authorized officer approves application

Member Activation

Generate member number and activate membership

B. Deposit transaction workflow

1. Select organization and branch.
2. Search customer/member.
3. Select financial account.
4. Enter deposit amount.
5. Validate account status and transaction limits.
6. Submit transaction.
7. Apply authorization if required.
8. Post transaction.
9. Generate accounting entries.
10. Update account balance.
11. Generate receipt.
    C. Loan workflow
12. Loan application.
13. Eligibility verification.
14. Guarantor verification.
15. Loan assessment.
16. Approval workflow.
17. Loan sanction.
18. Disbursement.
19. Generate repayment schedule.
20. Collect installments.
21. Calculate interest and penalties.
22. Close loan after settlement.
    D. Financial transaction and accounting workflow
    Business Transaction

Deposit / Withdrawal / Loan / Share

Validation & Authorization

Limits, approvals, business rules

Transaction Posting

Atomic database transaction

General Ledger Posting

Debit and credit entries

Account Balance

Financial Reports

Use a transactional posting mechanism to ensure that business transactions, account balances, and ledger entries cannot become inconsistent. 4. Technical architecture
For Credora, I recommend a Modular Monolith architecture initially. It provides strong module separation without introducing the operational complexity of microservices.
Frontend Applications
Admin ERP

Angular

Mobile App

Flutter

Member Portal

Angular

ASP.NET Core Web API

Authentication · Authorization · Validation · API Gateway Layer

Business Modules
Organization

Customers & Members

Shares & Deposits

Loans & Credit

Branch Operations

Accounting & GL

Treasury & Payments

HR & Inventory

Reports & Audit

Infrastructure Layer

EF Core · Dapper · Redis · Hangfire · File Storage · Logging

PostgreSQL

Shared database · Organization-scoped records · Financial transactions

Recommended technology stack
Layer Technology
Backend ASP.NET Core Web API (.NET 10)
Frontend Angular 22
Mobile Flutter
Database PostgreSQL
ORM Entity Framework Core
Complex queries Dapper
Authentication JWT + Refresh Token + MFA
Authorization RBAC + Organization/Branch scope
Background jobs Hangfire
Caching Redis
Real-time SignalR
API documentation OpenAPI / Swagger
Logging Serilog
Monitoring OpenTelemetry
File storage S3-compatible storage
Deployment Docker
CI/CD GitLab CI/CD or GitHub Actions

5. Application architecture and project structure
   Organize the backend by business modules, not just by technical layers.

Example:
Credora/
│
├── src/
│ ├── Credora.Api/
│ │
│ ├── BuildingBlocks/
│ │ ├── Domain/
│ │ ├── Application/
│ │ ├── Infrastructure/
│ │ └── Shared/
│ │
│ ├── Modules/
│ │ ├── Organization/
│ │ ├── Identity/
│ │ ├── Customer/
│ │ ├── Membership/
│ │ ├── ShareCapital/
│ │ ├── Deposit/
│ │ ├── Loan/
│ │ ├── BranchOperations/
│ │ ├── Accounting/
│ │ ├── Treasury/
│ │ ├── Payment/
│ │ ├── Inventory/
│ │ ├── HR/
│ │ ├── Reporting/
│ │ └── Notification/
│ │
│ └── Credora.Worker/
│
├── frontend/
│ ├── credora-admin/
│ ├── credora-portal/
│ └── credora-mobile/
│
├── database/
│ ├── migrations/
│ ├── seeds/
│ └── scripts/
│
├── deployment/
│ ├── docker/
│ └── ci-cd/
│
└── docs/
├── architecture/
├── database/
├── workflows/
└── api/

Each module should have its own Domain, Application, Infrastructure, and API integration boundaries where appropriate.

Avoid creating a separate database connection or separate deployment for each organization at the beginning. 6. Database design strategy
The database should support multiple organizations and multiple branches from the beginning.
Core database entities
Domain Important tables
Organization organizations, branches, departments, service_centers
Identity users, roles, permissions, user_organizations, user_branch_access
Customer customers, customer_addresses, customer_documents
Membership memberships, membership_applications, member_nominees
Shares share_products, share_accounts, share_transactions
Deposits deposit_products, financial_accounts, deposit_transactions
Loans loan_products, loan_applications, loans, loan_installments
Branch branch_days, teller_sessions, vault_sessions
Accounting account_groups, chart_of_accounts, journal_entries, journal_lines
Treasury bank_accounts, cash_transactions, bank_reconciliations
Payments payment_transactions, payment_methods, payment_callbacks
Inventory products, warehouses, stock_movements, purchase_orders
HR employees, attendance, payrolls
Audit audit_logs, approval_requests, approval_actions

Organization-level data ownership
For example, these tables should carry an organization_id:

- customers
- memberships
- financial_accounts
- loans
- share_accounts
- branches
- journal_entries
- employees
- inventory records
  Branch-specific records should also carry branch_id where relevant.

Recommended database rules:

1. Use UUID or another consistent primary-key strategy.
2. Enforce organization ownership using foreign keys and composite constraints where appropriate.
3. Ensure branch IDs belong to the same organization as the transaction.
4. Never trust organization_id supplied by the frontend without authorization checks.
5. Use organization context in every relevant query.
6. Use database transactions for financial posting.
7. Use immutable posted accounting records; corrections should use reversal entries.
8. Use unique constraints scoped to the organization, such as membership numbers and account numbers.
9. Use decimal types for all financial amounts, never floating-point types.
10. Maintain a complete audit history.
    Important distinction: Member and Financial Account
    Do not combine customer, member, and financial account into one database entity.

A recommended relationship is:
Customer

Identity and KYC information

Membership

Optional membership relationship with the organization

Financial Accounts

Share · Savings · Fixed Deposit · Loan

The financial account should reference the relevant customer and, where applicable, membership. This allows eligible non-members to use customer-level products without incorrectly creating membership records.

7. Implementation roadmap
   I recommend a 12-month development roadmap with phased releases.
   Credora development timeline
   Indicative timeline · 12 months
   Phase 01: Foundation & Architecture

Month 1

Architecture, organization, identity, permissions

Phase 02: Customer & Membership

Months 2–3

Customer, KYC, membership, shares

Phase 03: Financial Products

Months 4–5

Deposits, savings, loans, installment schedules

Phase 04: Branch & Accounting

Months 6–7

Teller, vault, cash, GL, treasury

Phase 05: Business Operations

Months 8–9

Payments, inventory, HR, procurement

Phase 06: Reporting & Digital

Month 10

Reports, analytics, portal, notifications

Phase 07: Testing & Pilot

Month 11

Integration, security, migration, UAT

Phase 08: Production Launch

Month 12

Deployment, training, rollout, support

Phase 01 – Foundation & Architecture
Goal: Establish the platform and organization-level infrastructure.

Implementation tasks:

- Define solution architecture.
- Create .NET API solution.
- Create Angular application.
- Configure PostgreSQL.
- Implement authentication.
- Implement user and role management.
- Implement organization management.
- Implement branch management.
- Implement organization/branch access restrictions.
- Configure logging, exception handling, and audit infrastructure.
- Set up Docker and CI/CD.
  Deliverable: A working platform where multiple organizations can be created and independently managed.
  Phase 02 – Customer & Membership
  Goal: Build the customer and member lifecycle.

Implementation tasks:

- Customer registration.
- Individual and organization customer profiles.
- KYC management.
- Document management.
- Membership application.
- Membership approval.
- Share subscription.
- Member number generation.
- Membership certificate.
- Member search and reports.
  Deliverable: Complete customer-to-member lifecycle.
  Phase 03 – Financial Products
  Goal: Build the core co-operative financial services.

Implementation tasks:

- Share product configuration.
- Share accounts and transactions.
- Deposit product configuration.
- Savings accounts.
- Fixed and recurring deposits.
- Interest calculation engine.
- Loan products.
- Loan application and approval.
- Loan disbursement.
- Repayment schedule.
- Loan collection and recovery.
  Deliverable: Operational financial products.
  Phase 04 – Branch Operations & Accounting
  Goal: Enable daily financial operations with integrated accounting.

Implementation tasks:

- Business day management.
- Teller sessions.
- Vault management.
- Cash collection and payment.
- Cash reconciliation.
- Chart of accounts.
- General ledger.
- Journal voucher.
- Automatic accounting posting.
- Trial balance.
- Financial statements.
- Treasury management.
  Deliverable: Integrated branch and accounting operations.
  Phase 05 – Business Operations
  Goal: Complete supporting ERP functionalities.

Implementation tasks:

- Payment gateway integration.
- Bank and mobile financial service integrations.
- Payment reconciliation.
- Procurement.
- Inventory and warehouse management.
- Fixed assets.
- Employee management.
- Payroll.
- Attendance and leave.
  Deliverable: Complete operational ERP.
  Phase 06 – Reporting & Digital Services
  Goal: Provide reporting and self-service facilities.

Implementation tasks:

- Organization dashboard.
- Branch dashboard.
- Financial reports.
- Member reports.
- Loan portfolio reports.
- Custom report generation.
- Member portal.
- Mobile application integration.
- SMS, email, and push notifications.
  Deliverable: Digital banking and reporting platform.
  Phase 07 – Testing & Pilot
  Goal: Verify the software using actual business scenarios.

Implementation tasks:

- Unit testing.
- Integration testing.
- Financial calculation testing.
- Double-entry accounting verification.
- Organization isolation testing.
- Branch authorization testing.
- Performance testing.
- Security testing.
- User acceptance testing.
- Data migration and reconciliation.
  Deliverable: Pilot-ready software.
  Phase 08 – Production Launch
  Goal: Launch Credora with real organizations.

Implementation tasks:

- Production server setup.
- Database deployment.
- SSL and security configuration.
- Organization onboarding.
- Branch configuration.
- Opening balance migration.
- User training.
- Production monitoring.
- Support and maintenance.
  Deliverable: Production-ready Credora.

8. Development priority
   Not all modules should be developed simultaneously. Prioritize the business-critical modules first.
   Priority Modules Importance
   P0 Organization, Identity, Customer, Membership Essential
   P0 Shares, Deposits, Loans Core business
   P0 Branch Operations, Accounting Financial integrity
   P1 Treasury, Payments, Reports Operational
   P1 Audit, Notifications Governance
   P2 Inventory, Procurement, HR, Payroll Supporting ERP
   P2 Member Portal, Mobile Banking Digital services
   P3 Advanced Analytics, Custom Reports Enhancements

My recommendation: Do not postpone accounting until the end. Develop the chart of accounts and financial posting architecture during Phase 01, then integrate and complete the accounting module alongside the financial products. 9. Essential non-functional requirements
Credora is financial software, so these requirements should be part of the architecture from the beginning.
Area Requirement
Security MFA, JWT, RBAC, secure sessions
Organization isolation Strict organization-level data access
Branch isolation Branch-level access control
Financial integrity Double-entry accounting
Transaction safety Atomic posting and idempotency
Auditability Immutable financial audit history
Performance Pagination, indexing, caching
Availability Automated backup and recovery
Scalability Horizontal API and worker scaling
Integration REST APIs and webhooks
Compliance Configurable regulatory reporting
Reliability Background jobs and retry handling

Additional financial controls:

- Maker-checker authorization for sensitive transactions.
- No direct modification of posted financial transactions.
- Reversal and adjustment mechanisms.
- Daily closing and reconciliation.
- Configurable transaction limits.
- Separate transaction date and posting date.
- Period locking after financial closing.
- Prevention of duplicate payment callbacks.

10. Suggested development team
    For a production-grade first release, a practical team could be:
    Role Suggested quantity
    Technical Lead / Architect 1
    Backend Developers (.NET) 2
    Frontend Developers (Angular) 2
    Database Engineer 1
    QA Engineer 1
    UI/UX Designer 1
    DevOps Engineer 1
    Business Analyst / Accounting Domain Expert 1

The accounting domain expert is particularly important. Financial workflows and accounting rules should be validated before implementation, not after development. 11. First release (MVP) scope
I would not launch all 17 modules in the first release.

Start with a working credit union management system that supports the complete financial lifecycle.
Credora MVP
Release 1

8 core capabilities
Planning checklist

0/8 selected

[ ] Multi-organization and branch management
[ ] User, roles and permissions
[ ] Customer and KYC management
[ ] Membership and share management
[ ] Savings and deposit management
[ ] Loan management
[ ] Teller and branch cash operations
[ ] Accounting and financial reporting

The first release should support at least one complete operational cycle:

1. Register an organization.
2. Create branches.
3. Register customers.
4. Convert eligible customers into members.
5. Subscribe shares.
6. Open savings accounts.
7. Collect deposits.
8. Apply for and disburse loans.
9. Collect loan installments.
10. Generate accounting entries.
11. Close the business day.
12. Generate financial reports.
    If this cycle works correctly, Credora has a solid foundation for expanding into a complete ERP.
13. Recommended next development documents
    Before writing code, I recommend preparing these technical documents in order:
    Order Document Purpose
    01 Software Requirements Specification (SRS) Define functional requirements
    02 Business Process Documentation Define financial workflows
    03 System Architecture Document Define technical architecture
    04 Database Design Document Define tables and relationships
    05 ER Diagram Visualize database structure
    06 API Specification Define endpoints and contracts
    07 Role & Permission Matrix Define access control
    08 Accounting Posting Rules Define debit/credit behavior
    09 UI/UX Design Specification Define screens and navigation
    10 Testing & Deployment Plan Define production readiness
