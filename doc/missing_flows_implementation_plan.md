# Missing Flows Implementation Plan

## Purpose and baseline

Close the gaps found by comparing the documented workflows in
[`credora_module_wise_erd_and_flows.md`](../credora_module_wise_erd_and_flows.md)
with the current staff portal and API. This is a scope and sequencing plan, not
a claim that the work is complete. Sequence by dependency rather than calendar
dates; confirm estimates after each design gate.

Already substantially present and not to be rebuilt: organization/staff access,
branch and teller operations, customer/KYC and membership review, core
accounting, and deposit-account opening plus teller cash deposits/withdrawals.
The deposit-account page currently says funding and ledger posting are
unavailable; reconcile that copy with the implemented teller cash workflow.

The main gaps are captured in the share, deposit, loan, HR, payment, inventory,
and notification modules. Optional member-portal provisioning is available
through an API but lacks a staff-portal action.

## Cross-cutting implementation rules

- Preserve organization and branch authorization at both API and data-access
  boundaries. Add explicit permissions for new actions and test unauthorized
  access.
- Financial writes must be idempotent and atomic with their journal posting.
  Posted entries remain immutable; corrections use reversals or adjustments.
- Use fixed-precision decimal amounts, explicit currency, effective dates, and
  business dates. Never infer successful payment or delivery from a request
  being queued.
- Record actor, decision, timestamps, and audit events for approvals, rejects,
  postings, callbacks, retries, and administrative changes.
- Keep current manual-recording features clearly distinguished from real
  payment, delivery, or accounting execution until the latter is implemented.

## Ordered workstreams

### 0. Confirm scope and financial design

Before adding financial state transitions:

- Confirm supported payment providers and channels, callback verification,
  reconciliation responsibilities, and provider sandbox access.
- Approve ledger-account mappings for share capital, deposit interest, loan
  principal/interest/fees, payroll, and inventory.
- Define the accounting date, period-lock behavior, approval limits, reversals,
  and idempotency rules for each posting type.
- Define product rules for deposit interest/maturity and loan accrual,
  installment allocation, arrears, settlement, and restructuring.
- Review current permissions and schemas for each workflow; add migrations
  incrementally and preserve existing organization data.

**Exit criteria:** approved state diagrams, permission matrix, posting rules,
and migration plan for each workstream below. Do not start real-money posting
before the relevant mappings and reversal rules are approved.

### 1. Complete staff-facing operational gaps

#### HR attendance and salary structures

- Add Angular screens to list and record attendance by employee and work date.
- Add salary-structure screens to list and create effective-dated basic pay,
  allowances, and deductions.
- Reuse the existing HR endpoints; validate employee, branch, dates, currency,
  and amounts in the UI, while retaining authoritative API validation.
- Show the salary inputs and calculation basis used for a payroll run so an
  approver can review the draft.

**Acceptance:** authorized users can record attendance and maintain salary
structures; duplicate attendance is prevented; payroll drafts show their
effective salary inputs and totals; users without HR permissions cannot read
or mutate these records.

**Implementation note:** new payroll drafts snapshot the selected employee
salary structures and currency. The current basis uses the latest structure
effective on period end, includes its full basic pay and allowances, subtracts
deductions, and does not apply attendance proration or tax withholding. Older
runs have no recoverable salary-input snapshot.

#### Member portal provisioning

- Add a staff action for an active member to link an eligible, active user with
  a confirmed email to the member portal account.
- Display existing linkage and actionable API errors; prevent duplicate user
  or member associations.
- Confirm whether member-facing portal screens are in this application or a
  separate client before expanding scope beyond provisioning.

**Acceptance:** the staff workflow can create and inspect a valid linkage, and
invalid, inactive, or already-linked users are rejected with a clear message.

#### Correct deposit workflow guidance

- Update the deposit-account page so it distinguishes account opening from
  teller cash transactions.
- Link users to the existing teller cash transaction flow for deposits and
  withdrawals; describe interest/maturity processing separately as not yet
  available until that workstream is delivered.

**Acceptance:** displayed guidance agrees with the available routes and
implemented posting behavior.

### 2. Automate notification delivery and retry

**Selected implementation scope:** email only through the existing SMTP
adapter; SMS and push remain unavailable until providers are selected. Retry
up to five total attempts with delays of 1 minute, 5 minutes, 15 minutes, and
1 hour. An ambiguous delivery outcome is terminal until an operator verifies
it, to avoid automatic duplicate sends.

- Keep the existing template and queued-message APIs; add a background
  dispatcher using the repository-approved job/worker mechanism.
- Implement channel adapters behind a provider boundary and store provider
  references and sanitized delivery errors.
- Claim queued work safely across worker instances; make attempts idempotent.
- Add bounded retry policy with backoff, next-attempt scheduling, terminal
  failure, and an operator-visible retry action where permitted.
- Update the delivery screen to show attempt history, next attempt, terminal
  state, and provider result instead of requiring staff to mark ordinary
  deliveries sent/failed manually.

**Acceptance:** success, transient failure, permanent failure, retry,
duplicate-worker, and provider-timeout cases are tested; a message is not
double-delivered because of a worker restart; exhausted retries are visible and
audited.

### 3. Deliver the payment workflow

- Add a payment list/detail/create/resolve/reconcile screen and typed Angular
  API service for the existing payment endpoints.
- Implement provider request handling and authenticated callback/webhook
  processing. Verify provider signature, amount, currency, reference, status,
  and replay/idempotency key before changing payment state.
- Define explicit pending, confirmed, rejected, failed, and reconciled
  transitions; preserve provider payload evidence without storing secrets.
- Add reconciliation reporting and safe handling of late, duplicate, or
  conflicting callbacks.
- Integrate payment completion with the originating business workflow only
  after each workflow defines its posting/settlement rules.

**Implementation note (manual UI delivered):** The staff portal now exposes the
existing payment list, create, confirm/reject, and reconcile endpoints. These
actions create and resolve manual records only; they do not call a provider,
verify callbacks or statements, or post to the ledger. Provider integration
remains gated on the scope and financial design decisions in workstream 0.
**Current direction:** keep payments manual-only; provider sandbox access is
unavailable and ledger posting is deferred.

**Acceptance:** staff can operate the documented payment lifecycle in the UI;
provider callbacks cannot confirm a mismatched or replayed payment; duplicate
requests/callbacks do not create duplicate financial effects; every transition
is permission-checked and audited.

### 4. Implement deposit interest and maturity processing

- Define accrual basis, day-count convention, rounding, credit frequency,
  effective policy selection, and treatment of deposits/withdrawals during an
  accrual period.
- Add an idempotent accrual/credit process using the policy version effective
  on each business date.
- Post interest expense and deposit liability together through the journal
  posting mechanism; respect closed accounting periods and reversal rules.
- Add maturity review and renewal/closure actions for term products, including
  early-withdrawal penalties where configured.
- Provide an operator view of accruals, upcoming maturities, exceptions, and
  posting references.

**Acceptance:** repeat processing does not double-credit; boundary dates,
policy changes, rounding, early withdrawal, and closed periods have tests;
posted interest always balances and can be traced to its policy version.

**Current direction:** the user deferred this workstream. If resumed, the
selected convention is ACT/365 Fixed with minimum period balance; account term
and maturity date, rounding and credit dates, penalty application, and ledger
and approval rules remain undecided.

### 5. Complete share-capital settlement

- Extend the existing membership share-subscription workflow with payment
  status and evidence, using the payment workflow from workstream 3.
- Define whether payment is required before subscription approval, membership
  final approval, or both; enforce the selected rule in the API, not only UI.
- Design the missing shareholding/allocation records and migration, including
  ownership, units, effective date, and reversals.
- On settlement, atomically post cash/receivable against the share-capital
  account and allocate units; prevent duplicate settlement and over-allocation.
- Add screens for payment status, allocated holdings, certificates/statements,
  and corrections through approved reversals.

**Acceptance:** an approved subscription cannot be represented as paid or
allocated without verified settlement; payment, journal, and holdings agree;
rejection/refund and reversal cases are auditable and idempotent.

### 6. Complete financial loan servicing

- Keep existing application assessment and manual records, but clearly label
  them as tracking until financial execution is available.
- Add a loan-account/disbursement transaction model and connect approved,
  sanctioned loans to the payment workflow and balanced journal posting.
- Define and implement interest/fee accrual, schedule generation, payment
  allocation, arrears, outstanding balance, payoff, and settlement rules.
- Connect repayment receipts to verified cash/payment transactions, then
  allocate principal, interest, and fees and post them atomically.
- Extend restructuring from request/assessment notes to explicit approve/reject
  decisions and, when approved, revised terms/schedules with preserved history.
- Add operator views for balances, schedules, payment history, arrears, and
  reversals.

**Acceptance:** disbursement and repayment change balances only through
verified, idempotent postings; schedules and allocations reconcile to the
ledger; restructuring decisions are explicit and preserve prior schedules;
end-to-end tests cover rejection, partial payment, late payment, reversal, and
settlement.

### 7. Implement inventory stock lifecycle

- Implemented organization-scoped quantity-only purchase orders with
  independent approval, multi-item lines, partial receipts linked to approved
  lines, and over-receipt prevention. Pending receipts reserve ordered quantity
  until approved or rejected. Direct receipts without a purchase order remain
  available.
- Confirm supported valuation and accounting treatment before adding cost
  records or posting rules.
- Calculate on-hand valuation from immutable movement history rather than
  maintaining an independently editable value balance.
- Post inventory and expense/clearing entries to the general ledger where
  required, with period-lock and reversal handling.

**Acceptance for remaining financial scope:** concurrent movements preserve
quantity and valuation; each accounting-relevant movement has a balanced,
traceable posting. The delivered quantity ledger prevents negative stock and
requires independent approval for orders and movements.

**Current direction:** the user chose to keep purchase orders and receipts
quantity-only. Organizations have a configured base currency, but inventory
purchase orders and receipts do not capture transactional cost, and costing
treatment for receipts, adjustments, and returns is not approved. Valuation
and general-ledger posting remain deferred pending a cost basis and accounting
decisions.

### 8. Integration, rollout, and documentation

- Add end-to-end tests for each approved workflow across UI, API, database,
  permissions, audit trail, idempotency, and ledger posting.
- Add migration upgrade tests using a representative existing database;
  verify rollback/recovery procedures without destructive resets.
- Update the module-flow document and in-app help so completed, manual-only,
  and not-yet-supported steps are unambiguous.
- Pilot financial workflows with test providers and controlled organizations
  before enabling production permissions or real provider credentials.
- Define monitoring and alerts for failed jobs, unreconciled payments,
  unbalanced/failed postings, stale approvals, and exhausted notification
  retries.

**Release gate:** no financial flow is called complete until its authorization,
failure/retry behavior, idempotency, audit trail, reconciliation, and
organization isolation are verified by automated tests and an operational
runbook.

## Dependency summary

```text
Scope and ledger/provider decisions
├── HR attendance/salary UI ── payroll payment and posting (later)
├── Member portal provisioning
├── Notification dispatcher and retry
├── Payment UI/provider integration
│   ├── Share settlement and allocation
│   └── Loan disbursement and repayment
├── Deposit interest/maturity ── general-ledger posting
└── Inventory movement model ── valuation and general-ledger posting
```
