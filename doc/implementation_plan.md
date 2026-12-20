# Credora Implementation Plan

## 1. Purpose

This plan turns [`temp.md`](./temp.md) into a sequenced delivery plan for the
Credora co-operative credit-union management system. It defines implementation
scope, dependencies, security and financial controls, phase gates, and rollout
criteria. It is not a claim that the listed capabilities are implemented.

## 2. Target architecture and decision reconciliation

### Organization boundary

The target in `temp.md` is a shared application and shared PostgreSQL database
with organization-level isolation:

```text
Credora Central
└── Organizations (independent co-operative credit unions)
    └── Branches
        ├── Departments
        └── Service Centers
```

In this plan, **Organization is the company/data-isolation boundary**. There is
no separate tenant or workspace layer. Each organization owns its customers,
members, accounts, branches, employees, accounting books, inventory, and
configuration. Users may be assigned to multiple organizations, with separate
organization and branch permissions.

This target conflicts with the earlier tenant-with-multiple-companies direction.
For this plan, the supplied `temp.md` is authoritative. Before applying schema
changes, reconcile the current un-applied `TenantPersistence` migration and
Tenant model: do not apply that migration; revise or remove the unused tenant
layer through code/migration changes that do not reset the local database.

### Technology and operating constraints

- Backend: ASP.NET Core Web API on .NET 10 using the existing modular-monolith
  and Clean Architecture project.
- Staff portal: Angular 22.
- Mobile: Flutter, in a later release.
- Database: PostgreSQL with EF Core; use Dapper only for measured complex
  reporting/query needs.
- Authentication: JWT access tokens and rotating refresh tokens, with
  organization/branch-scoped authorization.
- Other planned infrastructure: Hangfire, Redis, SignalR, OpenAPI, Serilog,
  OpenTelemetry, and S3-compatible file storage.
- Local development uses native PostgreSQL. Do not add Docker Compose or
  require Docker for local development.
- MFA is optional and account-level, implemented in the centralized
  authentication/security module using RFC 6238 TOTP, independent of
  authenticator vendor.
  It applies across organizations, branches, and clients. Do not bind MFA
  enrollment to a business module or organization assignment.
- Organization provisioning and invitation-based owner/staff onboarding are
  platform-administrator managed. Public organization self-registration stays
  closed unless explicitly approved after the organization-isolation gate.

## 3. Current application baseline

The current application already has a .NET API, Angular staff portal, local
PostgreSQL/EF Core setup, organization/branch administration, staff identity
and permissions, and member registration, approval, KYC status, nominees,
relationships, status changes, and profile history.

Important gaps against the target:

- The database and organization setup currently enforce one organization per
  deployment.
- Organization context is not yet enforced across all data access.
- Staff branch assignment exists, but multi-organization user assignments and
  per-organization roles do not.
- The current member workflow registers members directly; there is no separate
  Customer entity or customer-to-membership lifecycle.
- Share, deposit, loan, accounting, teller, treasury, payment, HR, inventory,
  reporting, digital banking, and notification modules remain future work.
- A Tenant domain entity and `TenantPersistence` migration were added as
  groundwork but are not applied. They conflict with this plan's
  organization-only ownership model and must be reconciled before the database
  schema is expanded.

## 4. Core data and access rules

### 4.1 Organization-owned records

Every organization-specific record must have an explicit `OrganizationId`
(database `organization_id`) or an enforced ownership path to an
organization-owned parent. This includes, at minimum:

- Customers, addresses, identity/KYC data, documents, and activity history.
- Membership applications, member profiles, nominees, and relationships.
- Share products, share accounts, transactions, certificates, and dividends.
- Deposit products/accounts/transactions and loan products/applications/loans.
- Branches, branch days, teller sessions, vaults, and cash transactions.
- Chart of accounts, journals, journal lines, cash/bank books, and periods.
- Bank accounts, payment configurations, treasury transactions, and
  reconciliation data.
- Employees, attendance, payroll, inventory locations, stock, suppliers,
  procurement, and fixed assets.

Global user identities and platform-level configuration use their own scope.
Organization and branch assignments are explicit join records; they must not be
inferred from a selected organization sent by the browser.

### 4.2 Authorization context

For each business request, the backend resolves and validates:

1. Authenticated user.
2. Organization assignment and organization-specific roles/permissions.
3. Active organization requested by the client.
4. Branch assignment when a branch-scoped operation is requested.
5. Permission and transaction limit required by the operation.

Apply the validated organization scope before filtering, counting, paging,
exporting, loading relationships, or mutating records. A user assigned to
multiple organizations must receive independent roles and permissions for each.
Changing active organization updates the request context but never grants new
access. Reject mismatched organization/branch relationships at both application
and database levels.

### 4.3 Database integrity

- Use UUID primary keys and organization-scoped unique constraints for business
  numbers, codes, accounts, customers/members, fiscal years, and other local
  identifiers.
- Add composite foreign keys or equivalent database constraints so a member,
  account, journal, transaction, or branch reference cannot cross organizations.
- Every posted financial transaction produces balanced double-entry journal
  lines in the same organization.
- Posting is atomic and idempotent. Posted entries are immutable; corrections
  use approved reversal/adjustment entries.
- Store monetary values as fixed-precision decimal types, never floating point.
- Keep transaction date separate from posting date. Enforce period locking and
  daily close controls.
- Maintain an immutable audit trail for financial activity and privileged
  access changes.

## 5. Customer and membership lifecycle

The target keeps Customer, Member, and Financial Account as separate concepts.
Eligible non-members may use organization-approved customer-level products;
opening a savings account does not itself create membership.

1. Register an individual or organization customer under an organization.
2. Capture organization-approved identification, contact, address, document,
   nominee, family, and introducer details.
3. Complete KYC/verification and record review evidence.
4. Submit a membership application and validate eligibility.
5. Fulfil the organization's required share subscription.
6. Obtain the required membership approval.
7. Activate membership, assign an organization-scoped member number, and
   preserve the original customer record.
8. Link multiple eligible financial accounts to the same customer and, where
   applicable, membership.
9. Enforce at most one membership for the same customer within one organization.
   The same person may separately qualify for membership in another
   organization.

Membership activation, share-subscription requirements, and approval must be
committed consistently. The current direct member registration flow should be
adapted rather than silently discarded.

## 6. Module scope and delivery mapping

| Module | Scope | Planned phase |
|---|---|---|
| 01 Organization & Administration | Organization profiles, registration/licensing, branches, service centers, departments/designations, fiscal years, business days/holidays, currency/configuration, activation/suspension | 1 |
| 02 User, Role & Access | Employee-user association, organization/branch assignments, organization-specific roles, sessions, locking/expiry, access history | 1 |
| 03 Customer Management | Individual/organization customers, contacts, addresses, KYC, documents, nominees, family, introducers, approval, status, history, duplicate detection | 2 |
| 04 Membership Management | Applications, eligibility, share requirements, approval, member number/certificate, classifications, KYC, status, transfer, resignation, history | 2 |
| 05 Share Management | Products/classes, purchase, transfer/redemption, certificates, dividends, statements, reports | 3 |
| 06 Deposit & Savings | Savings/fixed/recurring products, transactions, interest, maturity, renewal, dormancy, freeze/close, statements | 3 |
| 07 Loan & Credit | Products, applications, eligibility, guarantors/collateral, approval, sanction/disbursement, schedules, repayment, overdue/restructure/recovery/settlement | 3 |
| 08 Branch & Teller Operations | Business-day, teller/cashier sessions, vault, cash receipts/payments/transfers, reconciliation, shortage/excess, inter-branch transfers | 4 |
| 09 Accounting & General Ledger | Chart of accounts, journals/vouchers, AP/AR, cash/bank books, reconciliation, statements, close, immutable audit | 1 foundation; 4 completion |
| 10 Treasury & Cash | Bank accounts, cash position, inter-branch funds, reconciliation, liquidity, forecasting, approvals | 4 |
| 11 Payment & Collection | Cash/bank/cheque/MFS/gateway, collection, verification, callbacks, reconciliation, refunds | 5 |
| 12 Inventory & Procurement | Items, stock locations, suppliers, requisitions/orders, receiving, valuation, assets/depreciation/disposal | 5 |
| 13 HR & Payroll | Employees, attendance/leave, salary/payroll, benefits, employee loans, separation, accounting integration | 5 |
| 14 Reports & Analytics | Organization/branch dashboards, member/product/loan/cash/GL/audit reports, controlled exports | 6 |
| 15 Digital Banking & Member Portal | Member/customer portal, mobile app, balances, statements, transfers, service requests, notifications | 6 |
| 16 Notification & Communication | SMS/email/push, reminders, templates, delivery logs, approval and transaction messages | 6 |
| 17 System Configuration, Audit & Compliance | Organization settings, approvals, audit, login/access history, documents, backup monitoring, regulatory/export controls, API/security policies, limits | Cross-cutting; gates in every phase |

## 7. Twelve-month roadmap

The durations below are indicative from `temp.md`; dependency or compliance
work may change the dates. Do not compress security, accounting, or validation
gates to preserve a calendar target.

### Phase 01 — Foundation and architecture (Month 1)

**Goal:** multiple independent organizations can be configured and securely
administered.

- Inventory existing code, migrations, API routes, roles, and single-organization
  assumptions.
- Resolve the un-applied Tenant model/migration against organization-only scope.
- Define organization/branch ownership, user-organization assignments,
  organization-specific roles, and the permission matrix.
- Implement administrator-managed organization provisioning and scoped branch,
  department, designation, service-center, fiscal-year, and business-day setup.
- Complete verified organization owner onboarding by invitation email; keep
  public self-registration closed unless explicitly approved after isolation
  tests pass.
- Enforce organization and branch scope in the API and persistence layer.
- Start the chart-of-accounts and financial posting design; do not defer ledger
  architecture until after financial products.
- Establish error handling, logging, audit events, secrets, CI, backup, and
  restore practices.

**Progress:** the API now has password-based staff login, short-lived JWT access
tokens, rotating refresh tokens in an HttpOnly cookie, account lockout, and
organization assignments with role-permission checks. Business API queries
require an authenticated, active organization assignment; the
`X-Organization-Id` header alone no longer grants scope. Public organization
registration remains closed. The staff portal has a protected sign-in flow
and keeps access tokens in memory, selecting only organizations returned by
the authenticated session. A platform administrator can be bootstrapped from
deployment secrets
after applying migrations with `Bootstrap__PlatformAdministrator__Email` and
`Bootstrap__PlatformAdministrator__Password`. Development uses an ephemeral
JWT key; non-development deployments must provide
`Authentication__SigningKey` with at least 32 bytes. MFA enrollment is optional;
users who enroll verify a six-digit, 30-second TOTP code or single-use recovery
code at login, with an opt-in email OTP fallback to the verified account
address. Email codes are single-use and rate-limited. Authenticator secrets are
protected using ASP.NET Core Data Protection, whose key ring must be persisted
and shared across API instances. Access tokens
identify TOTP/recovery sessions with `amr=mfa` and lower-assurance email
fallback sessions with `amr=email_otp`, allowing sensitive-operation policies
to require authenticator-verified MFA.
The acceptance gate is not yet complete. Platform administrators create
organizations, set a total staff-seat limit, and issue seven-day, single-use
owner invitations. Each organization starts with a reserved Owner role holding
all organization permissions. Owners invite staff and manage their roles and
assignments; the reserved Owner role cannot be assigned or edited through
organization staff administration. Seat usage is the total of active
assignments for active, email-verified users and unexpired, unrevoked
invitations, so the owner's active assignment or pending invitation consumes
one seat. Expired or revoked invitations and disabled assignments release
capacity. Capacity is enforced when inviting staff, including under concurrent
requests.
The configured development database now uses the consolidated schema baseline,
including the staff-seat limit; its migration history was rebaselined without
changing schema or application data. SMTP settings remain environment-configured
and must be provided before invitations can be sent. End-to-end invitation
verification, two-organization isolation, concurrency against PostgreSQL, and
production migration adoption remain acceptance work.

**Acceptance gate:** create at least two organizations with separate branches
and users; demonstrate cross-organization reads and writes are rejected;
organization switching only permits assigned organizations; migrations do not
drop or silently convert existing data; owner email verification is required
before login.

### Phase 02 — Customer and membership (Months 2-3)

- Implement individual and organization customer profiles, addresses, KYC,
  documents, nominees, family, introducers, approvals, status, and history.
- Add membership applications, eligibility, share-subscription requirements,
  approvals, activation, scoped member numbering, and certificates.
- Preserve customer identity when membership is activated.
- Add company-independent duplicate detection only where legally safe; enforce
  membership uniqueness within an organization.
- Adapt existing member workflow and screens to the customer-first flow.

**Progress:** the API adds customer profiles and organization-scoped addresses,
plus draft/submission membership applications gated on verified KYC and
existing-member checks. Authenticated, organization-authorized KYC review
decisions now update customer status and append an organization-scoped review
record with reviewer attribution, evidence summary, notes, and timestamp.
The staff portal now includes an organization-scoped customer directory,
basic profile creation, customer-address listing and entry, and KYC review
history/decision entry; customer list, detail, and create responses omit
identity numbers, birth date, and address. The direct member-activation route
remains disabled; the staff portal supports draft and submission flows and
membership activation now occurs only after the full staged membership
workflow. Customer profiles now support organization-scoped
family-member, nominee, and introducer contact records; these records do not
define nominee allocation or eligibility. The related-party schema migration
is applied locally. Customer documents now have
organization-scoped metadata, private local filesystem storage, a 3 MiB
PDF/JPEG/PNG allowlist, and ClamAV scanning before storage and download. The
staff portal supports upload, listing, and authenticated download; the
document-metadata schema migration is additive and applied locally. The
customer profile also displays the latest 100 organization-scoped activity
events covering profile changes, KYC, document access, and membership
application decisions; older events are not backfilled. Its schema migration
is additive and applied locally.
Membership submission enforces verified KYC, individual customers aged 18 or
older (calculated using the UTC civil date), no existing membership, and an
active savings-type deposit account. Eligibility review is a distinct stage
before share subscription. Eligible applications can record multiple
organization-configured share-product subscriptions; each request captures the
effective policy version, unit denomination, currency, and calculated tracking
value. Configured minimum units apply per request and maximum units are enforced
across non-rejected requests for that product. A different staff member must
approve or reject each request with notes. Final membership approval requires
at least one approved subscription and no pending subscription requests,
rechecks customer KYC/eligibility and the active savings account, and creates
an active member with an opaque generated member number. Final approval excludes
the application creator, submitter, and eligibility reviewer. Subscription
approval is manual tracking only: it does not collect or transfer funds, post
to the ledger, or allocate shares. The share-subscription schema is included in
the applied consolidated baseline. Jurisdiction-specific KYC requirements
beyond these approved gates and actual share-account/ledger processing remain
outstanding. The earlier membership-review schema migration is additive and
applied locally. Active member records now have an on-demand printable
certificate view containing the organization identity, member name/number, and
activation date. Printing or saving as PDF does not create a separately issued
certificate record; official wording, signatures/stamps, serial numbering,
reissue, and revocation rules still need compliance-owner approval.
National ID duplicate detection remains limited to the active organization; its
database uniqueness constraint and API conflict handling protect concurrent
creation attempts. Cross-organization matching and name/contact-based matching
remain disabled pending a documented legal basis and false-positive policy.
Focused tests cover same-organization conflicts, other-organization non-matches,
and the organization-scoped unique index; broader end-to-end isolation
acceptance remains outstanding.
Invite-only account onboarding and optional account-level TOTP MFA are
implemented, but SMTP deployment configuration, public organization
self-registration, and the full acceptance gate remain outstanding.

**Acceptance gate:** full customer-to-member workflow passes with maker-checker,
audit attribution, duplicate tests, and organization-isolation tests.

### Phase 03 — Financial products (Months 4-5)

- Implement share product/account configuration, purchase, transfer, redemption,
  certificates, dividends, and member statements.
- Implement savings, fixed, recurring, and other approved deposit products,
  transactions, interest, maturity, renewal, dormancy, freeze/close, and
  statements.
- Implement loan products, applications, assessment, guarantors/collateral,
  approval, sanction, disbursement, schedules, repayment, penalties, overdue,
  restructuring, recovery, settlement, and write-off controls.
- Integrate all financial commands with the ledger design started in Phase 01.

**Progress:** Organization-scoped share product configuration is implemented
for product code, name, share class, and unit denomination in the organization's
currency. Product values allow up to four decimal places. The catalog also
supports nullable, organization-entered minimum/maximum subscription units,
transfer/redemption permissions, minimum holding period, dividend method, and
dividend rate. No policy numbers are seeded. Membership subscriptions are
tracked against effective product policy without money movement; share accounts,
share allocation, and ledger posting remain out of scope. The product-catalog
and share-policy schemas are included in the applied consolidated baseline.
Deposit product categories are configurable
per organization (savings, special, fixed, recurring, monthly savings, and double
deposit). The catalog now supports nullable, organization-entered annual rate,
interest calculation and credit frequency, minimum/maximum balances and terms,
maturity instructions, and early-withdrawal permission/penalty. No numeric
values are seeded; interest calculations and transactions remain unimplemented.
The deposit-policy schema is included in the applied consolidated baseline.
Deposit-account opening now accepts KYC-verified customers and active
deposit products, creates a zero-opening-balance request, and requires a
different staff member to approve or reject it with notes. The account captures
the product-policy version effective when the request is made. The portal
provides account opening and an approval queue; opening does not collect funds
or post to the ledger. Account references are opaque generated identifiers;
the organization's final account-number format remains to be decided. The
deposit-account schema is included in the applied consolidated baseline. Loan
product categories are configurable per organization (general, personal, SME, education,
emergency, and business). The initial catalog also supports organization-entered
annual rate, calculation method, term range, repayment frequency, grace period,
fees, and guarantor/collateral requirements; it seeds no numeric values. Its
policy schema is included in the applied consolidated baseline. Loan policy
changes now close the prior effective period and append an auditable policy version. Product
forms apply changes immediately by default or accept a future local effective
time, stored in UTC; product APIs expose policy history. New loan
applications retain a reference to the version effective at creation, and draft
revisions for the same product preserve that version. The policy-version
migration creates a baseline version for each existing product, but leaves
pre-existing applications without a version because their historical terms
cannot be reconstructed. Loan policy versions are included in the applied
consolidated baseline. Deposit and share policy changes now also close the prior
effective period and append audited versions, with the same immediate or
future-effective behavior; their product APIs expose policy history. The
deposit/share policy versions are included in the applied consolidated baseline.
Baseline versions for existing products begin at migration time because earlier
policy-effective dates are unavailable.
All three product edit pages now show the policy timeline, including scheduled,
effective, and historical status, effective periods, recording metadata, and a
summary of the stored terms.
Deposit accounts now reference the immutable product-policy version effective
at the opening request. Membership share-subscription tracking references its
effective product-policy version, but share accounts, share allocation,
interest calculations, automated decisions, payment execution, and ledger
integration remain unimplemented.
Loan application intake now records editable drafts for
organization customers and active products. Drafts can be submitted for
eligibility review and receive a manual Eligible, Not eligible, or More
information required assessment with required notes, reviewer attribution, and
append-only history. The creator and submitter cannot assess; a request for
more information may be reassessed. No KYC or lending eligibility criteria are
automated. Eligible applications can receive one manual approve/decline
decision with required notes from a separate approver; the creator and submitter
cannot decide. The eligibility reviewer may also make the final decision,
allowing one checker to complete both review stages. After approval, an
authorized staff member can record one manually entered positive amount up to
the requested amount, in the application currency, with required notes. The
creator and submitter cannot sanction; a prior eligibility reviewer or
approver may do so. The sanctioner records an approved term alongside the
amount, bounded by the application's immutable effective loan-product policy
version. Sanctioning is blocked until every policy field required for
sanctioning is explicitly configured; missing values are not treated as
defaults. Policy-based processing fees and amortization schedules are
generated atomically after payout approval. After
sanction, a staff member can request
payout through their own open teller session or a manually executed bank
transfer with a reference and date. Teller cash is reserved while the request
is pending. Another authorized staff member must approve or reject it; approval
validates the configured per-product loan receivable and funding asset accounts
and open accounting period, then atomically posts a balanced journal entry.
The requesting staff member cannot resolve their own request. Payout history
and journal posting are retained on the application. Successful posting also
opens an active, organization-scoped servicing account and records an immutable
opening subledger entry linked to that journal posting. Principal outstanding
starts at the disbursed amount; policy processing fees are charged at
disbursement without reducing proceeds or interest-bearing principal. The
approved policy generates flat or reducing-balance installments at weekly,
fortnightly, or monthly frequency, with scheduled interest and a final
installment balance adjustment. Staff can trigger interest accrual on or after
a due date; the action is idempotent and posts debit receivable/credit
interest-income journal lines in an open accounting period. Legacy
tracking-only disbursement entries are not backfilled to the ledger or
subledger. The schema migrations for payout, account creation, and sanction
terms are applied to the local database. After a posted disbursement, authorized
staff can record one immutable principal-only schedule with chronological due
dates and positive installments totaling exactly the recorded amount. The
schedule recorder cannot record repayment entries against it. This does not
calculate interest or fees, collect payments, or post to the ledger. Authorized
staff can record multiple partial repayment entries against a scheduled
installment, capped at its remaining principal. Entries require payment dates
and notes, are idempotent on retry, and do not confirm receipt, collect or post
funds, apply interest or fees. Another staff member must append a receipt
confirmation with evidence notes to a tracking entry; the entry recorder cannot
confirm it, while earlier loan workflow participants may. Unconfirmed
entries do not reduce confirmed principal. An installment becomes overdue on
the calendar day after its due date when confirmed receipts do not cover its
scheduled principal (zero-day grace period, compared with the staff portal's
local calendar date). Confirmations are manual staff attestations; there is no
external payment-source integration. They do not process or transfer funds or
post to the ledger. Penalties are not applied. Staff can capture guarantors
linked to other organization customers and descriptive collateral details
(with an optional organization-customer owner) while the application is
eligible and before its approval decision. Capture is information-only and
does not verify guarantees, valuations, ownership, eligibility, enforceability,
or security rights.
Restructuring requests can be recorded after a repayment schedule exists,
and a staff member other than the requester can append an assessment. An
assessed request can then be approved by a staff member other than the requester;
the assessor may also approve it. Approval records a replacement principal,
term, effective date, and notes, updates the sanction and servicing principal,
and replaces the schedule with a policy-generated schedule while retaining
request, assessment, and approval history.

**Loan lifecycle still outstanding:**

- Charge-reversal audit and arrears-aging trend export are implemented. The
  loan application response exposes charge-reversal request/approval history,
  and the reports page exports daily arrears trend snapshots by date range.
- Reconcile repayments against external bank or teller evidence and add
  exception/reversal workflows. Teller-cash and bank-transfer repayments support
  idempotent recording and separate receipt confirmation. Confirmed repayment
  reversals now have request/approval separation and post compensating
  receivable/funding journal lines while restoring principal and interest.
  Unconfirmed entries remain tracking-only.
- Complete arrears collection workflows and policy exceptions, including
  repayment reversals and lifecycle reject/reversal history. Overdue reporting
  uses policy grace periods and 1-30, 31-60, 61-90, and over-90-day buckets.
- Settlement waivers and lifecycle reject/reversal history are implemented.
  Recovery, payoff, settlement, and write-off requests support independent
  approval or rejection, idempotency, audit history, open-period validation,
  and atomic journal/subledger posting. Payoff/write-off close the account,
  recovery reduces balances, and settlement credits the full balance with a
  partial cash debit plus waiver expense debit.
- Define and enforce organization-approved eligibility/affordability checks,
  and verify guarantor and collateral eligibility, ownership, valuation, and
  enforceability. Current eligibility decisions and security capture are
  manual and informational.
- Complete loan export detail and transaction-level reconciliation. The
  portfolio report and CSV now include active/closed account counts,
  disbursements, outstanding principal/interest/charges, confirmed collections,
  policy-grace-period arrears buckets, and receivable-ledger reconciliation.

**Next loan implementation target:** external payment reconciliation and
refund/exceptions. Lifecycle rejects, settlement waivers, arrears snapshots,
trend reporting/export, charge/repayment reversals, and retry automation are
implemented. External gateway/bank reconciliation remains outstanding.

**Policy configuration decision:** the initial regulatory profile targets
Bangladesh co-operative societies. Financial product policies are configurable
per organization and product, using each society's approved bylaws and
applicable directives. Do not hard-code universal rates, fees, limits, or
durations; require the organization to configure approved values before those
terms are used. Policy changes must be auditable and effective-dated so existing
applications or accounts retain the terms that applied when they were created.
The initial configuration scope is loan pricing, terms, repayment frequency,
grace periods, fees, and security requirements; deposit pricing, balances,
terms, maturity, and early-withdrawal rules; and share subscription limits,
transfer/redemption rules, and dividend method. Numeric values remain unset
until configured by each organization.

**Acceptance gate:** policy-derived schedule and charge calculations,
disbursement and repayment posting, idempotency and reversal handling,
approval/maker-checker controls, overdue and penalty rules, restructuring,
recovery, settlement and write-off workflows, organization isolation, audit
attribution, operational reports, and subledger-to-ledger reconciliation pass.

### Phase 04 — Branch operations and accounting (Months 6-7)

- Implement business-day open/close, teller sessions, cash balances, vaults,
  teller-to-teller and inter-branch transfers, cash reconciliation, shortages,
  and excess reporting.
- Complete chart of accounts, journals/vouchers, atomic posting, cash/bank books,
  AP/AR foundations, trial balance, financial statements, and period/fiscal-year
  close.
- Add treasury accounts, cash position, bank reconciliation, liquidity, and
  approval workflows.

**Progress:** an organization-scoped chart-of-accounts setup is available in
the API and staff portal. Organizations can define account codes, names, account
types, normal balances, parent hierarchies, active status, and whether an
account is eligible for direct posting. Codes are unique within each
organization, parent links are protected by composite organization-scoped
foreign keys, and invalid cycles or cross-organization parents are rejected.
No standard chart is seeded, and chart setup itself does not create balances or
financial transactions. Staff can create, edit, and discard balanced draft
journal vouchers with 2-100 lines using active, posting-enabled accounts from
the current organization. Amounts use exact decimal text at the API boundary
and fixed four-place decimal storage. Drafts do not post or affect balances;
organizations can configure non-overlapping accounting periods with arbitrary
date ranges. A different staff member must close a period, and closure is
blocked while draft vouchers remain in its range. Period closure is permanent.
Voucher posting now requires a separate posting permission and a checker other
than the voucher creator, an open accounting period containing the posting date,
and an organization-scoped idempotency key. Posting atomically records an
immutable ledger-entry snapshot and the posted state; draft transaction dates
remain distinct from posting dates. Database constraints enforce one posting
per voucher and unique posting request keys; application guards and PostgreSQL
triggers prevent edits/deletes to posted vouchers, postings, and ledger entries.
Staff can browse posted entries in the general ledger, filtering by posting
date, account, reference, or description, with debit/credit totals for the
filtered result.
Staff can request a reversal of a posted voucher as a new exact-opposite draft.
Reversals keep the original posting and ledger entries immutable, require a
separate reason, allow only one reversal request per posting, and require a
different staff member plus an open accounting period before posting.
The trial balance aggregates posted ledger entries for an inclusive
posting-date range by account and reports gross debit/credit columns plus a
balanced indicator. It remains a movement report rather than an opening-balance
book; it only includes accounts with posted entries in the selected range.
Financial statements now include an income statement for the selected posting
period and a balance sheet cumulative through the selected end date. Assets,
liabilities, equity, and current-period net income are derived from posted
ledger entries; the response reports whether assets equal liabilities, equity,
and net income.
The chart, draft-voucher, accounting-period, posting, and reversal schema
migrations have been applied to the configured development database. Account balances now provide opening,
period debit/credit movement, and closing balances for active accounts using
normal-balance orientation. Branch business-day tracking now allows one open
day per active branch, requires later dates in sequence, and records the opener
and closer. Closed days are immutable. Branch-day closure snapshots teller cash
counts, expected totals, variance totals, and discrepant-session counts. A
different authorized staff member must acknowledge any variance before closure.
Branch-day and teller-session schema migrations have been applied to the
configured development database.
Teller sessions now open only against an open business day, capture an exact
four-place opening cash float in organization currency, and permit one
session per teller per business day. A teller can close only their own session
by recording a cash count; expected cash includes accepted same-day, same-branch
teller transfers and posted deposit/withdrawal transactions. Transfer requests reserve the sender's available cash, require
acceptance by the receiving teller, and can be cancelled by the sender. Pending
transfers block either session from closing, and completed transfers are
immutable. The system records exact cash-count shortages or excesses, with an
explanation required for any variance. Branch-day close snapshots the expected
and counted totals, net variance, and number of discrepant teller sessions once
all sessions are closed. Variances are reported but not required to be resolved
before closure; if any teller session has a variance, a different authorized
staff member must acknowledge it with a note before closing. The acknowledgement
records review, not a cash adjustment. Teller cash deposits and withdrawals
are recorded for active savings and special-deposit accounts. Branches map a
posting-enabled asset account and deposit products map a posting-enabled
liability account. A different authorized staff member must approve each
transaction; approval atomically records the immutable account transaction and
balanced journal posting in an open accounting period. Pending transactions do
not affect balances and block teller-session or business-day close. Posted cash
movement updates derived deposit-account balances and teller expected cash.
Term-deposit and recurring-deposit handling, cash limits, and configurable
approval thresholds remain future work. The deposit cash transaction schema is
included in the applied consolidated baseline.
Accounting-policy approval remains future work.

**Acceptance gate:** every posted transaction has balanced entries; business-day
close reconciles; reversals preserve audit history; no cross-organization ledger
references are possible.

### Phase 05 — Business operations (Months 8-9)

- Payment reconciliation now posts confirmed deposit settlements atomically:
  funding account debit and deposit liability credit, linked to a unique journal
  posting. Gateway/MFS callbacks use a public callback-key route, optional
  HMAC-SHA256 signing-secret verification, payload hashes, and idempotent
  confirmed/rejected state. Partial/full refunds and refund idempotency keys
  remain tracked and can produce exact settlement journal reversals with a
  separate reversal idempotency key. Provider adapter calls and real webhook
  delivery remain outstanding.
- Procurement purchase-order unit prices and immutable receipt valuation lots
  are implemented. Fixed assets and straight-line monthly depreciation are
  implemented with asset/accumulated-depreciation/expense account mappings,
  open-period validation, idempotency, and posted depreciation runs. Supplier
  receipts now post debit inventory/credit accounts payable; issues, returns,
  and decreases can post debit consumption expense/credit inventory. Remaining
  work is weighted-average/FIFO consumption allocation and reconciliation.
- Add employee records, attendance, leave, salary structures, payroll,
  benefits/deductions, and payroll accounting integration.
- Add organization-scoped permissions and accounting controls for all modules.

**Progress:** Phase 05 has started with an organization-scoped payment
reconciliation foundation. The API now records pending payment instructions,
enforces organization and currency scope, and supports maker-checker confirmation,
rejection, idempotent retries, callback/provider references, and reconciliation
references. Maker and checker roles are separated in application logic and
payment permissions are included in organization role configuration. The
additive payment-transactions migration is applied locally. External adapters, provider settlement reversal/refund posting, and real
webhook signature configuration are still outstanding.
The inventory foundation now has organization-scoped suppliers, stock locations,
and inventory items with units, weighted-average/FIFO valuation selection,
unit cost, reorder level, active status, and scoped uniqueness. API/portal setup
is available, but purchase-order unit prices, valuation lots/ledger,
fixed assets, valuation posting, and reconciliation remain outstanding.
The HR/payroll foundation now has organization-scoped employees, attendance
records, dated salary structures, and idempotent payroll runs. Payroll runs
support draft, submit, approve, and reject states with separate submitter and
approver actors. Employee self-service, leave management, benefits, payslip
details, salary posting to the general ledger, and separation processing remain
outstanding.
The Phase 06 reporting foundation now exposes an organization-scoped dashboard
with branch, customer, active member, deposit-account, loan-application,
employee, pending-payroll, and posted-ledger totals. A controlled trial-balance
CSV export is permission-gated and organization-scoped. Interactive analytics,
PDF/Excel exports, notification delivery, member portal/mobile services, and
audit/export delivery logging remain outstanding. The staff portal now presents
responsive data-driven charts for organization activity, ledger balance,
income-statement totals, and largest account balances, with consistent
navigation and page icons; historical trend charts and drill-down analytics
remain outstanding.

**Acceptance gate:** payment reconciliation, inventory reconciliation,
organization isolation, payroll approval, and GL integration tests pass.

### Phase 06 — Reporting and digital services (Month 10)

- Add organization/branch dashboards and member, share, deposit, loan, teller,
  cash, GL, employee, and audit reports.
- Add controlled Excel/PDF/CSV export and any approved custom reporting.
- Add member/customer portal and mobile integration for authorized balances,
  statements, payments, loans, deposits, service requests, and notifications.
- Add SMS/email/push templates, preferences, delivery logs, and reminders.

**Progress:** Phase 06 notification foundation now supports organization-scoped
email, SMS, and push templates plus an idempotent notification outbox with
pending, sent, failed, and cancelled delivery states. Staff can queue messages
and record provider references or delivery errors; actual SMS/push adapters,
preference enforcement, scheduled reminders, retry workers, and provider
callbacks remain outstanding. Member/customer portal authentication and
member-level balance/statement/transfer access remain separate outstanding work.

**Progress:** the member/customer portal foundation now provides a separate
`member_portal` login claim, rotating refresh support, organization-scoped
member-to-user provisioning, member profile lookup, own deposit-account
balances, deposit statements, and loan summaries. Staff provisioning requires
an active member and confirmed user account. Transfers, service requests,
member-facing Angular/mobile screens, and separate member MFA challenge UX
remain outstanding.

**Progress:** Phase 07 testing has begun with focused member-portal isolation
tests covering active-member profile resolution, cross-organization account
rejection, composite member/customer foreign keys, and organization-scoped
portal query filters. PostgreSQL integration, branch-authorization end-to-end,
performance, accessibility, backup/restore, and pilot rehearsal remain.

**Acceptance gate:** report totals reconcile to source ledgers, exports respect
organization scope, and member access is separate from staff access.

### Phase 07 — Testing and pilot (Month 11)

- Run unit, PostgreSQL integration, API authorization, end-to-end, financial
  calculation, double-entry, organization-isolation, branch-access, performance,
  security, and accessibility testing.
- Rehearse data migration with explicit mappings, opening balances, and
  reconciliation.
- Complete backup/restore, incident response, monitoring, user acceptance,
  training, and rollback exercises.
- Pilot with selected organizations/branches; reconcile activity daily.

**Progress:** Phase 07 now includes a `/health/ready` PostgreSQL readiness
check, a reproducible release-verification script, custom-format PostgreSQL
backup tooling, and a confirmation-gated restore script. The 48 legacy
migrations are consolidated into one current-schema baseline; the configured
development database's history was rebaselined without changing schema or data.
Existing databases must be at the latest legacy migration and backed up before
running the guarded adoption SQL. The consolidated baseline was applied to an
isolated temporary schema on PostgreSQL and that schema was removed; the
configured API also reports PostgreSQL readiness. Restore operations require
the exact target database name and are not applied automatically.
Customer-document filesystem backup ownership remains separate from database
backup ownership. An isolated PostgreSQL drill backed up a synthetic source
database, restored it into a fresh target, verified its test row, and confirmed
that a mismatched restore confirmation is rejected; temporary databases and
the archive were removed. This validates the scripts, not a production restore
rehearsal or customer-document recovery. Dashboard report tests now verify
that organization-scoped totals exclude another organization's branches and
reject requests without an active organization. The .NET suite now passes with
229 tests; the latest release-verification run passed with 224 tests, no
pending EF model changes, and a successful staff-portal build. These in-memory
report tests do not replace full PostgreSQL integration. Focused
organization-scope middleware tests now verify permission-claim propagation,
cross-organization denial, rejection of inactive or unverified users, and
rejection of requests missing an organization header; these do not replace
full API authorization end-to-end testing. A focused PostgreSQL-backed HTTP
smoke test against `/api/v1/branches` verified unauthenticated `401`, missing
organization `400`, unassigned organization `403`, permitted read `200`, and
missing-permission `403`. The temporary database, test login, API process, and
migration script were removed afterward.
The mobile sidebar now hides its closed drawer from keyboard focus and
assistive technology while retaining its expanded-state label and Escape
behavior. The Angular production build passes; broader accessibility and
performance assessment remain outstanding. A browser accessibility check found
that reusable form-field IDs were duplicated on component hosts, preventing
labels from naming their controls; the shared controls now keep IDs on the
actual input elements. Browser verification confirms the login email and
password fields expose their labels and hint descriptions. Existing inventory
and HR workflows now have separate supplier, location, item, employee, and
payroll routes; teller sessions, cash transfers, and cash transactions are
separate route-specific views with permission-aware sidebar links. Notification
templates and delivery history, staff invitations, roles, and assignments, and
the loan-application queue and individual application workflows are now reached
through separate routes. Full PostgreSQL
integration, broader API authorization coverage across routes, pilot
rehearsal, production backup/restore rehearsal, and owner approval remain
outstanding.

**Acceptance gate:** no unresolved critical isolation or accounting defects;
business, finance, security, compliance, and operations owners approve the
pilot.

### Phase 08 — Production launch (Month 12)

- Prepare production infrastructure, TLS, secret management, database access,
  monitoring, backup, and recovery.
- Configure organizations and branches; migrate approved opening balances and
  verify totals.
- Train users, launch in controlled waves, monitor operations, and provide
  support.
- Maintain a documented rollback and incident process during rollout.

**Progress:** Phase 08 launch guardrails now include non-development HSTS,
required signing-key and Data Protection configuration, a go-live verification
script, secret-externalization guidance, PostgreSQL migration verification,
health/readiness endpoints, and a backup/restore process. Tracked application
configuration no longer contains the development database password.
Production TLS termination, reverse-proxy forwarding, secret-store integration,
approved migration SQL, opening-balance reconciliation, monitoring dashboards,
incident ownership, rollout waves, and authorized sign-off remain outstanding.

**Acceptance gate:** authorized go-live approval and reconciled opening balances.

## 8. First-release MVP

Prioritize the complete operational cycle rather than building all 17 modules
at once. The MVP must include:

1. Multi-organization and branch management.
2. Users, roles, and permissions.
3. Customer and KYC management.
4. Membership and share management.
5. Savings and deposit management.
6. Loan management.
7. Teller and branch cash operations.
8. Accounting and financial reporting.

The release is not complete until an end-to-end scenario succeeds:

1. Register an organization and branches.
2. Register and verify customers.
3. Apply for membership and meet share requirements.
4. Approve and activate membership.
5. Open share and savings accounts.
6. Collect deposits.
7. Apply for, approve, and disburse a loan.
8. Collect loan installments.
9. Post balanced accounting entries for all financial activity.
10. Reconcile and close the branch business day.
11. Generate organization-scoped financial reports.

## 9. Cross-cutting quality and release controls

- **Security:** authentication, RBAC, organization/branch isolation, session
  management, account locking/expiry, optional account-level TOTP MFA, limits,
  secret handling, and security review.
- **Financial integrity:** atomic transaction posting, balanced journals,
  idempotency, reversal/adjustment flow, daily reconciliation, posting-date
  controls, and locked periods.
- **Auditability:** immutable financial activity history, maker-checker
  evidence, user/login history, and export/access logs.
- **Privacy/compliance:** validate jurisdiction-specific NID/KYC, document
  access, retention, consent, and regulator reporting with the accountable
  compliance owner before production implementation.
- **Reliability:** pagination/indexing, retry-safe jobs, duplicate-callback
  protection, health monitoring, automated backup, and tested restore.
- **Data isolation tests:** at minimum, two organizations with disjoint users,
  one user assigned to two organizations with different roles, and branch
  restricted users. Test list, detail, search, update, delete, aggregates,
  reports, exports, and background jobs.
- **Database migration:** review generated SQL; do not reset or drop the local
  PostgreSQL database; do not apply the unaligned tenant migration.
- **Definition of done:** business rules, API/UI, persistence constraints,
  migration review, focused tests, authorization evidence, documentation, and
  applicable owner sign-off.

## 10. Priority and sequencing

- **P0:** organization/branch, identity and access, customers, membership,
  shares, deposits, loans, branch operations, and accounting.
- **P1:** treasury, payments, reports, audit, and notifications.
- **P2:** inventory, procurement, HR/payroll, member portal, and mobile banking.
- **P3:** advanced analytics, custom reporting, and later enhancements.

Accounting design starts in Phase 01 and is completed alongside financial
products and branch operations. It must not be postponed until the end of the
product roadmap.

## 11. Documents and approvals required

Prepare or approve these artifacts before their dependent implementation:

1. Software requirements specification.
2. Business process and approval workflows.
3. System architecture and organization-isolation model.
4. Database design and ER diagram.
5. API specification.
6. Organization/branch role and permission matrix.
7. Accounting posting rules and chart-of-accounts policy.
8. UI/UX screen and navigation specification.
9. Testing, migration, and deployment plan.
10. Regulatory, KYC/AML, privacy, retention, and audit requirements.

## 12. Open decisions

- Configure SMTP through `Email__Smtp__Host`, `Email__Smtp__Port`,
  `Email__Smtp__EnableStartTls`, `Email__Smtp__Username`,
  `Email__Smtp__Password`, `Email__Smtp__FromAddress`,
  `Email__Smtp__FromName`, and `Email__Smtp__VerificationBaseUrl`. Keep
  credentials in an environment secret store; the verification base URL is the
  staff portal origin.
- Confirm organization onboarding abuse controls and whether platform
  super-administrators may suspend organizations.
- Confirm local and production backup/restore ownership and hosting approach.
- Confirm regulator/licensing requirements, accounting policies, product
  calculations, payment-provider contracts, data residency, and retention.
- Approve membership certificate wording, signature/stamp requirements, and
  any persistent issuance, numbering, reissue, or revocation controls before
  treating the printable certificate as an official instrument.
- Confirm any additional jurisdiction-specific customer/member eligibility
  requirements with the responsible compliance owner before production use.
