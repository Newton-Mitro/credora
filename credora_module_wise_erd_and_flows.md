# Credora — Module-wise ERD & Business Flow Diagrams

**Source:** PostgreSQL 16.16 schema dump uploaded in this conversation.
**Schema inventory:** 69 tables, 114 declared foreign-key constraints.

## Reading this document
- ERD diagrams use the tables and declared foreign keys found in the SQL dump.
- `PK` and `FK` markers identify primary-key and foreign-key columns. A column may be both when part of a key.
- `OrganizationId` is shown where it is a declared column; many relationships are organization-scoped composite foreign keys.
- Process diagrams describe a reasonable workflow inferred from the schema and constraints. They are not proof that the application implements every step or status transition.
- Diagrams omit some audit columns (`CreatedAt`, `UpdatedAt`, `CreatedById`, `UpdatedById`) where they do not help explain the business relationship.

## 1. Overall module architecture

```mermaid
flowchart TB
  ORG[Organization & Access] --> BR[Branch & Teller]
  ORG --> MEM[Customer & Membership]
  MEM --> SH[Share Capital]
  MEM --> DEP[Savings & Deposits]
  MEM --> LOAN[Loan Origination & Repayment]
  BR --> DEP
  BR --> LOAN
  BR --> PAY[Payments]
  SH --> GL[General Ledger]
  DEP --> GL
  LOAN --> GL
  PAY --> GL
  HR[Employees & Payroll] --> GL
  INV[Inventory & Suppliers] --> GL
  GL --> REP[Financial Reporting / Reconciliation]
  OPS[Notifications & Audit] -. monitors .-> ORG
  OPS -. monitors .-> MEM
  OPS -. monitors .-> GL
```

## 2. Module-wise ERDs and flows

### 01. Organization, Identity & Access

**Purpose:** Organization setup → create roles and permissions → invite user → user accepts invitation → assign organization/branch/role → authenticate → authorize each request.

**ERD**

```mermaid
erDiagram
  organizations {
    uuid Id PK
    varchar(30) Code
    varchar(200) Name
    text RegistrationNumber
    text Address
    text Phone
    text Email
    varchar(3) CurrencyCode
    integer StaffSeatLimit
    integer Status
  }
  organization_roles {
    uuid Id PK
    varchar(50) Code
    varchar(100) Name
    uuid OrganizationId FK
  }
  organization_role_permissions {
    uuid OrganizationId PK, FK
    uuid RoleId PK, FK
    varchar(100) PermissionCode PK
  }
  organization_user_assignments {
    uuid UserId PK, FK
    uuid OrganizationId PK, FK
    uuid RoleId FK
    uuid BranchId FK
    boolean IsActive
    uuid Id
  }
  organization_invitations {
    uuid Id PK
    varchar(256) Email
    varchar(256) NormalizedEmail
    varchar(100) DisplayName
    uuid RoleId FK
    uuid BranchId FK
    varchar(64) TokenHash
    timestamptz ExpiresAt
    timestamptz AcceptedAt
    timestamptz RevokedAt
    uuid OrganizationId FK
  }
  AspNetUsers {
    uuid Id PK
    text DisplayName
    boolean IsActive
    boolean IsPlatformAdministrator
    boolean EmailOtpEnabled
    varchar(256) UserName
    varchar(256) NormalizedUserName
    varchar(256) Email
    varchar(256) NormalizedEmail
    boolean EmailConfirmed
    text PasswordHash
    text PhoneNumber
    boolean PhoneNumberConfirmed
    boolean TwoFactorEnabled
    timestamptz LockoutEnd
    boolean LockoutEnabled
    integer AccessFailedCount
  }
  AspNetRoles {
    uuid Id PK
    varchar(256) Name
    varchar(256) NormalizedName
  }
  AspNetUserRoles {
    uuid UserId PK, FK
    uuid RoleId PK, FK
  }
  AspNetUserClaims {
    integer Id PK
    uuid UserId FK
    text ClaimType
    text ClaimValue
  }
  AspNetRoleClaims {
    integer Id PK
    uuid RoleId FK
    text ClaimType
    text ClaimValue
  }
  AspNetUserLogins {
    text LoginProvider PK
    text ProviderKey PK
    text ProviderDisplayName
    uuid UserId FK
  }
  AspNetUserTokens {
    uuid UserId PK, FK
    text LoginProvider PK
    text Name PK
    text Value
  }
  MfaEmailOtpChallenges {
    uuid UserId PK, FK
    varchar(64) CodeHash
    timestamptz ExpiresAt
    timestamptz LastSentAt
    timestamptz SendWindowStartedAt
    integer SendsInWindow
    integer FailedAttempts
    integer Version
  }
  refresh_tokens {
    uuid Id PK
    uuid UserId FK
    uuid FamilyId
    varchar(64) TokenHash
    varchar(32) AuthenticationMethod
    timestamptz ExpiresAt
    timestamptz RevokedAt
    varchar(64) ReplacedByTokenHash
    integer Version
  }
  AspNetRoles ||--o{ AspNetRoleClaims : "RoleId"
  AspNetUsers ||--o{ AspNetUserClaims : "UserId"
  AspNetUsers ||--o{ AspNetUserLogins : "UserId"
  AspNetRoles ||--o{ AspNetUserRoles : "RoleId"
  AspNetUsers ||--o{ AspNetUserRoles : "UserId"
  AspNetUsers ||--o{ AspNetUserTokens : "UserId"
  AspNetUsers ||--o{ MfaEmailOtpChallenges : "UserId"
  organization_roles ||--o{ organization_invitations : "RoleId_Organiza~"
  organization_roles ||--o{ organization_role_permissions : "RoleId_Org~"
  organizations ||--o{ organization_roles : "OrganizationId"
  AspNetUsers ||--o{ organization_user_assignments : "UserId"
  organization_roles ||--o{ organization_user_assignments : "RoleId_Org~"
  AspNetUsers ||--o{ refresh_tokens : "UserId"
```

**Business flow**

```mermaid
flowchart TD
 A[Create organization] --> B[Configure organization roles]
 B --> C[Assign permission codes]
 C --> D[Invite staff member]
 D --> E{Invitation accepted?}
 E -- No --> F[Expire or revoke invitation]
 E -- Yes --> G[Create or link identity user]
 G --> H[Create organization assignment]
 H --> I[Authenticate]
 I --> J{MFA required?}
 J -- Yes --> K[Verify email OTP]
 J -- No --> L[Issue session and refresh token]
 K --> L
 L --> M[Authorize by organization, role and branch]
```

### 02. Branch, Business Day & Teller Operations

**Purpose:** Create branch → open business day → open teller session with opening cash → process cash operations → transfer cash between tellers if needed → count cash → close teller session → close branch day and record variance.

**ERD**

```mermaid
erDiagram
  branches {
    uuid Id PK
    varchar(30) Code
    varchar(200) Name
    uuid CashAccountId FK
    text Address
    text Phone
    boolean IsActive
    uuid OrganizationId FK
  }
  branch_business_days {
    uuid Id PK
    uuid BranchId FK
    date BusinessDate
    timestamptz OpenedAt
    uuid OpenedById
    timestamptz ClosedAt
    uuid ClosedById
    boolean IsClosed
    numeric(18,4) ExpectedCashTotal
    numeric(18,4) CountedCashTotal
    numeric(18,4) CashVarianceTotal
    integer CashVarianceCount
    varchar(500) CashVarianceAcknowledgementReason
    uuid OrganizationId FK
  }
  teller_sessions {
    uuid Id PK
    uuid BranchBusinessDayId FK
    uuid TellerUserId
    timestamptz OpenedAt
    numeric(18,4) OpeningCash
    numeric(18,4) ClosingCash
    numeric(18,4) CashVariance
    varchar(500) VarianceReason
    varchar(3) CurrencyCode
    timestamptz ClosedAt
    uuid ClosedById
    boolean IsClosed
    uuid OrganizationId FK
  }
  teller_cash_transfers {
    uuid Id PK
    uuid FromTellerSessionId FK
    uuid ToTellerSessionId FK
    numeric(18,4) Amount
    varchar(500) Reason
    varchar(20) Status
    timestamptz RequestedAt
    uuid RequestedById
    timestamptz ResolvedAt
    uuid ResolvedById
    uuid OrganizationId FK
  }
  branches ||--o{ branch_business_days : "BranchId_OrganizationId"
  teller_sessions ||--o{ teller_cash_transfers : "FromTellerSessionId_O~"
  teller_sessions ||--o{ teller_cash_transfers : "ToTellerSessionId_Org~"
  branch_business_days ||--o{ teller_sessions : "BranchBusinessDayId_Or~"
```

**Business flow**

```mermaid
flowchart TD
 A[Select branch] --> B[Open branch business day]
 B --> C[Open teller session]
 C --> D[Record opening cash]
 D --> E[Process teller transactions]
 E --> F{Cash transfer needed?}
 F -- Yes --> G[Request teller cash transfer]
 G --> H{Accepted?}
 H -- Yes --> I[Update teller cash custody]
 H -- No --> E
 F -- No --> J[Count closing cash]
 I --> J
 J --> K[Calculate variance]
 K --> L[Record reason / acknowledgement]
 L --> M[Close teller session]
 M --> N[Close branch business day]
```

### 03. Customer, Membership & KYC

**Purpose:** Register customer → capture addresses, related parties and documents → KYC review → submit membership application → review and final decision → create member record after approval → optionally link member portal account.

**ERD**

```mermaid
erDiagram
  customers {
    uuid Id PK
    uuid BranchId FK
    integer CustomerType
    varchar(200) OrganizationName
    varchar(100) FirstName
    varchar(100) LastName
    date DateOfBirth
    varchar(100) NationalId
    varchar(100) PassportNumber
    text Phone
    text Email
    text Address
    integer Status
    uuid OrganizationId FK
  }
  customer_addresses {
    uuid Id PK
    uuid CustomerId FK
    integer AddressType
    varchar(200) Line1
    varchar(200) Line2
    varchar(100) City
    varchar(100) District
    varchar(100) Region
    varchar(30) PostalCode
    varchar(3) CountryCode
    uuid OrganizationId FK
  }
  customer_documents {
    uuid Id PK
    uuid CustomerId FK
    varchar(150) Title
    varchar(255) FileName
    varchar(100) ContentType
    bigint SizeBytes
    varchar(64) Sha256
    uuid OrganizationId FK
  }
  customer_activities {
    uuid Id PK
    uuid CustomerId FK
    varchar(60) ActivityType
    uuid OrganizationId FK
  }
  customer_kyc_reviews {
    uuid Id PK
    uuid CustomerId FK
    uuid ReviewerUserId FK
    varchar(40) Decision
    varchar(2000) EvidenceSummary
    varchar(1000) Notes
    timestamptz ReviewedAt
    uuid OrganizationId FK
  }
  customer_related_parties {
    uuid Id PK
    uuid CustomerId FK
    integer PartyType
    varchar(150) Name
    varchar(100) Relationship
    varchar(256) Email
    varchar(30) Phone
    uuid OrganizationId FK
  }
  membership_applications {
    uuid Id PK
    uuid CustomerId FK
    varchar(50) ApplicationNumber
    varchar(30) Status
    timestamptz SubmittedAt
    uuid SubmittedByUserId
    uuid ReviewedByUserId
    timestamptz ReviewedAt
    varchar(1000) ReviewNotes
    uuid FinalReviewedByUserId
    timestamptz FinalReviewedAt
    varchar(1000) FinalReviewNotes
    integer Revision
    uuid OrganizationId FK
  }
  members {
    uuid Id PK
    uuid CustomerId FK
    varchar(50) MemberNumber
    integer Status
    timestamptz ActivatedAt
    uuid OrganizationId FK
  }
  member_portal_accounts {
    uuid Id PK
    uuid UserId
    uuid CustomerId FK
    uuid MemberId FK
    boolean IsActive
    uuid OrganizationId FK
  }
  customers ||--o{ customer_activities : "CustomerId_OrganizationId"
  customers ||--o{ customer_addresses : "CustomerId_OrganizationId"
  customers ||--o{ customer_documents : "CustomerId_OrganizationId"
  customers ||--o{ customer_kyc_reviews : "CustomerId_OrganizationId"
  customers ||--o{ customer_related_parties : "CustomerId_OrganizationId"
  customers ||--o{ member_portal_accounts : "CustomerId_OrganizationId"
  members ||--o{ member_portal_accounts : "MemberId_OrganizationId"
  customers ||--o{ members : "CustomerId_OrganizationId"
  customers ||--o{ membership_applications : "CustomerId_OrganizationId"
```

**Business flow**

```mermaid
flowchart TD
 A[Register customer] --> B[Capture profile and addresses]
 B --> C[Upload KYC documents]
 C --> D[Record related parties]
 D --> E[Submit for KYC review]
 E --> F{KYC decision}
 F -- Rejected / more evidence --> G[Request correction or additional evidence]
 G --> C
 F -- Approved --> H[Create membership application]
 H --> I[Review membership application]
 I --> J{Final decision}
 J -- Rejected --> K[Close application as rejected]
 J -- Approved --> L[Create member number and member record]
 L --> M[Activate member]
 M --> N[Link member portal account if requested]
```

### 04. Share Capital

**Purpose:** Configure share product and effective policy → membership application requests share units → calculate subscription value → authorized decision → approve/reject → on approval, collect payment and post share capital to GL.

**ERD**

```mermaid
erDiagram
  share_products {
    uuid Id PK
    varchar(30) Code
    varchar(120) Name
    varchar(50) ShareClass
    numeric(18,4) UnitValue
    varchar(3) CurrencyCode
    boolean IsActive
    numeric(18,4) MinimumSubscriptionUnits
    numeric(18,4) MaximumSubscriptionUnits
    boolean TransferAllowed
    boolean RedemptionAllowed
    integer MinimumHoldingPeriodDays
    varchar(30) DividendMethod
    numeric(7,4) DividendRatePercent
    uuid OrganizationId FK
  }
  share_product_policy_versions {
    uuid Id PK
    uuid ShareProductId FK
    timestamptz EffectiveFrom
    timestamptz EffectiveTo
    varchar(50) ShareClass
    numeric(18,4) UnitValue
    numeric(18,4) MinimumSubscriptionUnits
    numeric(18,4) MaximumSubscriptionUnits
    boolean TransferAllowed
    boolean RedemptionAllowed
    integer MinimumHoldingPeriodDays
    varchar(30) DividendMethod
    numeric(7,4) DividendRatePercent
    uuid OrganizationId FK
  }
  share_subscriptions {
    uuid Id PK
    uuid MembershipApplicationId FK
    uuid ShareProductId FK
    uuid ShareProductPolicyVersionId FK
    numeric(18,4) Units
    numeric(18,4) UnitValue
    numeric(18,4) TotalValue
    varchar(3) CurrencyCode
    varchar(30) Status
    uuid RequestedByUserId
    uuid DecidedByUserId
    timestamptz DecidedAt
    varchar(1000) DecisionNotes
    integer Revision
    uuid OrganizationId FK
  }
  share_subscription_decision_records {
    uuid Id PK
    uuid ShareSubscriptionId FK
    varchar(30) Decision
    uuid DecidedByUserId
    timestamptz DecidedAt
    varchar(1000) Notes
    uuid OrganizationId FK
  }
  share_products ||--o{ share_product_policy_versions : "ShareProductId~"
  share_subscriptions ||--o{ share_subscription_decision_records : "Sha~"
  share_product_policy_versions ||--o{ share_subscriptions : "ShareProd~"
  share_products ||--o{ share_subscriptions : "ShareProductId_Organizat~"
```

**Business flow**

```mermaid
flowchart TD
 A[Configure share product] --> B[Publish policy version]
 B --> C[Member application selects share product]
 C --> D[Enter units]
 D --> E[Calculate total value]
 E --> F[Submit share subscription]
 F --> G[Record decision]
 G --> H{Approved?}
 H -- No --> I[Reject / return for correction]
 H -- Yes --> J[Collect subscription payment]
 J --> K[Post share capital journal]
 K --> L[Confirm shareholding]
```

### 05. Savings & Deposit Accounts

**Purpose:** Configure deposit product and policy → open customer deposit account → record opening decision → teller records deposit/withdrawal transaction → approval/resolution → successful posting creates journal posting and updates deposit liability.

**Interest and maturity status:** Product policy fields include a rate, simple/compound method, credit frequency, term bounds, and an early-withdrawal penalty percentage. Interest accrual/credit and maturity processing are not implemented. Deposit accounts do not yet store a selected term or maturity date, and accrual convention, rounding, penalty application, and interest-expense posting rules remain undecided.

**ERD**

```mermaid
erDiagram
  deposit_products {
    uuid Id PK
    varchar(30) Code
    varchar(120) Name
    varchar(30) Type
    varchar(3) CurrencyCode
    uuid DepositLiabilityAccountId FK
    boolean IsActive
    numeric(7,4) AnnualInterestRatePercent
    varchar(30) InterestCalculationMethod
    varchar(30) InterestCreditFrequency
    numeric(18,4) MinimumBalance
    numeric(18,4) MaximumBalance
    integer MinimumTermMonths
    integer MaximumTermMonths
    varchar(40) MaturityInstruction
    boolean AllowEarlyWithdrawal
    numeric(7,4) EarlyWithdrawalPenaltyPercent
    uuid OrganizationId FK
  }
  deposit_product_policy_versions {
    uuid Id PK
    uuid DepositProductId FK
    timestamptz EffectiveFrom
    timestamptz EffectiveTo
    varchar(30) Type
    numeric(7,4) AnnualInterestRatePercent
    varchar(30) InterestCalculationMethod
    varchar(30) InterestCreditFrequency
    numeric(18,4) MinimumBalance
    numeric(18,4) MaximumBalance
    integer MinimumTermMonths
    integer MaximumTermMonths
    varchar(40) MaturityInstruction
    boolean AllowEarlyWithdrawal
    numeric(7,4) EarlyWithdrawalPenaltyPercent
    uuid OrganizationId FK
  }
  deposit_accounts {
    uuid Id PK
    uuid BranchId FK
    uuid CustomerId FK
    uuid DepositProductId FK
    uuid DepositProductPolicyVersionId FK
    varchar(40) AccountReference
    varchar(3) CurrencyCode
    numeric(18,4) OpeningBalance
    varchar(30) Status
    integer Revision
    uuid OrganizationId FK
  }
  deposit_account_opening_decisions {
    uuid Id PK
    uuid DepositAccountId FK
    varchar(20) Decision
    uuid ApproverUserId FK
    timestamptz DecidedAt
    varchar(1000) Notes
    uuid OrganizationId FK
  }
  deposit_cash_transactions {
    uuid Id PK
    uuid DepositAccountId FK
    uuid TellerSessionId FK
    uuid CashAccountId FK
    uuid DepositLiabilityAccountId FK
    uuid IdempotencyKey
    numeric(18,4) Amount
    varchar(20) Type
    varchar(30) Status
    varchar(50) Reference
    varchar(500) Notes
    timestamptz RecordedAt
    uuid RecordedById
    timestamptz ResolvedAt
    uuid ResolvedById
    varchar(500) RejectionReason
    uuid JournalPostingId FK
    integer Revision
    uuid OrganizationId FK
  }
  deposit_accounts ||--o{ deposit_account_opening_decisions : "DepositA~"
  deposit_product_policy_versions ||--o{ deposit_accounts : "DepositPro~"
  deposit_products ||--o{ deposit_accounts : "DepositProductId_Organiza~"
  deposit_accounts ||--o{ deposit_cash_transactions : "DepositAccountId~"
  deposit_products ||--o{ deposit_product_policy_versions : "DepositPro~"
```

**Business flow**

```mermaid
flowchart TD
 A[Configure deposit product] --> B[Create effective policy version]
 B --> C[Customer requests account]
 C --> D[Create deposit account]
 D --> E[Opening decision]
 E --> F{Approved?}
 F -- No --> G[Reject or return]
 F -- Yes --> H[Activate account]
 H --> I[Teller records cash transaction]
 I --> J[Pending approval]
 J --> K{Authorized resolution}
 K -- Reject --> L[Record rejection reason]
 K -- Post --> M[Create journal posting]
 M --> N[Update deposit liability ledger]
 N --> O[Mark transaction posted]
```

### 06. Loan Origination & Repayment

**Purpose:** Configure loan product/policy → submit application → eligibility assessment → verify guarantors/collateral → approval and sanction → record disbursement → create repayment schedule/installments → record repayments and receipt confirmation → handle restructuring requests where applicable.

**ERD**

```mermaid
erDiagram
  loan_products {
    uuid Id PK
    varchar(30) Code
    varchar(120) Name
    varchar(30) Type
    varchar(3) CurrencyCode
    boolean IsActive
    numeric(7,4) AnnualRatePercent
    varchar(30) InterestCalculationMethod
    integer MinimumTermMonths
    integer MaximumTermMonths
    varchar(30) RepaymentFrequency
    integer GracePeriodDays
    numeric(7,4) ProcessingFeePercent
    numeric(7,4) LateFeePercent
    boolean RequiresGuarantor
    boolean RequiresCollateral
    uuid OrganizationId FK
  }
  loan_product_policy_versions {
    uuid Id PK
    uuid LoanProductId FK
    timestamptz EffectiveFrom
    timestamptz EffectiveTo
    numeric(7,4) AnnualRatePercent
    varchar(30) InterestCalculationMethod
    integer MinimumTermMonths
    integer MaximumTermMonths
    varchar(30) RepaymentFrequency
    integer GracePeriodDays
    numeric(7,4) ProcessingFeePercent
    numeric(7,4) LateFeePercent
    boolean RequiresGuarantor
    boolean RequiresCollateral
    uuid OrganizationId FK
  }
  loan_applications {
    uuid Id PK
    uuid BranchId FK
    uuid CustomerId FK
    uuid LoanProductId FK
    uuid LoanProductPolicyVersionId FK
    varchar(50) ApplicationNumber
    numeric(18,4) RequestedAmount
    varchar(3) CurrencyCode
    varchar(1000) Purpose
    varchar(30) Status
    timestamptz SubmittedAt
    uuid SubmittedByUserId
    integer Revision
    uuid OrganizationId FK
  }
  loan_eligibility_assessments {
    uuid Id PK
    uuid LoanApplicationId FK
    varchar(40) Decision
    uuid ReviewerUserId
    timestamptz AssessedAt
    varchar(1000) Notes
    uuid OrganizationId FK
  }
  loan_application_approvals {
    uuid Id PK
    uuid LoanApplicationId FK
    varchar(20) Decision
    uuid ApproverUserId
    timestamptz DecidedAt
    varchar(1000) Notes
    uuid OrganizationId FK
  }
  loan_application_collateral {
    uuid Id PK
    uuid LoanApplicationId FK
    uuid OwnerCustomerId FK
    varchar(100) Type
    varchar(1000) Description
    varchar(1000) Notes
    uuid OrganizationId FK
  }
  loan_application_guarantors {
    uuid Id PK
    uuid LoanApplicationId FK
    uuid GuarantorCustomerId FK
    varchar(100) Relationship
    varchar(1000) Notes
    uuid OrganizationId FK
  }
  loan_application_sanctions {
    uuid Id PK
    uuid LoanApplicationId FK
    numeric(18,4) SanctionedAmount
    varchar(3) CurrencyCode
    uuid SanctionedByUserId
    timestamptz SanctionedAt
    varchar(1000) Notes
    uuid OrganizationId FK
  }
  loan_application_disbursement_records {
    uuid Id PK
    uuid LoanApplicationId FK
    numeric(18,4) Amount
    varchar(3) CurrencyCode
    uuid RecordedByUserId
    timestamptz RecordedAt
    varchar(1000) Notes
    uuid OrganizationId FK
  }
  loan_application_repayment_schedules {
    uuid Id PK
    uuid LoanApplicationId FK
    numeric(18,4) TotalPrincipal
    varchar(3) CurrencyCode
    uuid RecordedByUserId
    timestamptz RecordedAt
    varchar(1000) Notes
    uuid OrganizationId FK
  }
  loan_application_repayment_installments {
    uuid Id PK
    uuid RepaymentScheduleId FK
    integer InstallmentNumber
    date DueDate
    numeric(18,4) PrincipalAmount
    uuid OrganizationId FK
  }
  loan_application_repayment_entries {
    uuid Id PK
    uuid LoanApplicationId FK
    uuid InstallmentId FK
    uuid IdempotencyKey
    numeric(18,4) Amount
    date PaymentDate
    uuid RecordedByUserId
    timestamptz RecordedAt
    varchar(1000) Notes
    uuid OrganizationId FK
  }
  loan_application_repayment_receipt_confirmations {
    uuid Id PK
    uuid RepaymentEntryId FK
    uuid ConfirmedByUserId
    timestamptz ConfirmedAt
    varchar(1000) EvidenceNotes
    uuid OrganizationId FK
  }
  loan_application_restructuring_requests {
    uuid Id PK
    uuid LoanApplicationId FK
    uuid IdempotencyKey
    uuid RequestedByUserId
    timestamptz RequestedAt
    varchar(1000) RequestNotes
    uuid OrganizationId FK
  }
  loan_application_restructuring_assessments {
    uuid Id PK
    uuid RestructuringRequestId FK
    uuid AssessedByUserId
    timestamptz AssessedAt
    varchar(1000) AssessmentNotes
    uuid OrganizationId FK
  }
  loan_applications ||--o{ loan_application_approvals : "LoanApplicatio~"
  loan_applications ||--o{ loan_application_collateral : "LoanApplicati~"
  loan_applications ||--o{ loan_application_disbursement_records : "Loa~"
  loan_applications ||--o{ loan_application_guarantors : "LoanApplicati~"
  loan_application_repayment_installments ||--o{ loan_application_repayment_entries : "loan_application_repayme~"
  loan_applications ||--o{ loan_application_repayment_entries : "LoanAp~"
  loan_application_repayment_schedules ||--o{ loan_application_repayment_installments : "loan_application_re~"
  loan_application_repayment_entries ||--o{ loan_application_repayment_receipt_confirmations : "loan_appli~"
  loan_applications ||--o{ loan_application_repayment_schedules : "Loan~"
  loan_application_restructuring_requests ||--o{ loan_application_restructuring_assessments : "loan_application~"
  loan_applications ||--o{ loan_application_restructuring_requests : "L~"
  loan_applications ||--o{ loan_application_sanctions : "LoanApplicatio~"
  loan_product_policy_versions ||--o{ loan_applications : "LoanProductP~"
  loan_products ||--o{ loan_applications : "LoanProductId_OrganizationId"
  loan_applications ||--o{ loan_eligibility_assessments : "LoanApplicat~"
  loan_products ||--o{ loan_product_policy_versions : "LoanProductId_Or~"
```

**Business flow**

```mermaid
flowchart TD
 A[Configure loan product and policy] --> B[Submit loan application]
 B --> C[Eligibility assessment]
 C --> D{Eligible?}
 D -- No --> E[Decline or request more information]
 D -- Yes --> F[Verify guarantors and collateral]
 F --> G[Approval decision]
 G --> H{Approved?}
 H -- No --> I[Reject application]
 H -- Yes --> J[Record sanction]
 J --> K[Record disbursement]
 K --> L[Create repayment schedule]
 L --> M[Generate installments]
 M --> N[Record repayment]
 N --> O[Confirm repayment receipt]
 O --> P[Update installment / outstanding balance]
 P --> Q{Restructuring requested?}
 Q -- Yes --> R[Assess restructuring request]
 R --> S[Approve or reject restructuring]
 Q -- No --> T[Continue until settled]
 S --> T
```

### 07. General Ledger & Accounting Control

**Purpose:** Configure chart of accounts → create accounting periods → prepare journal voucher and debit/credit lines → validate balanced totals and open period → post voucher → write immutable ledger entries → reverse via a new reversal posting when required.

**ERD**

```mermaid
erDiagram
  accounting_periods {
    uuid Id PK
    varchar(30) Code
    varchar(150) Name
    date StartDate
    date EndDate
    boolean IsClosed
    timestamptz ClosedAt
    uuid ClosedById
    uuid OrganizationId FK
  }
  chart_of_accounts {
    uuid Id PK
    varchar(30) Code
    varchar(150) Name
    varchar(20) AccountType
    varchar(10) NormalBalance
    uuid ParentAccountId FK
    boolean AllowDirectPosting
    boolean IsActive
    uuid OrganizationId FK
  }
  journal_vouchers {
    uuid Id PK
    uuid BranchId FK
    date TransactionDate
    varchar(300) Description
    varchar(100) Reference
    varchar(3) CurrencyCode
    varchar(20) Status
    uuid ReversalOfPostingId FK
    varchar(500) ReversalReason
    uuid OrganizationId FK
  }
  journal_voucher_lines {
    uuid Id PK
    uuid JournalVoucherId FK
    uuid ChartOfAccountId FK
    varchar(10) Side
    numeric(18,4) Amount
    varchar(150) Description
    uuid OrganizationId FK
  }
  journal_postings {
    uuid Id PK
    uuid BranchId FK
    uuid JournalVoucherId FK
    date PostingDate
    timestamptz PostedAt
    uuid PostedById
    uuid IdempotencyKey
    uuid OrganizationId FK
  }
  journal_ledger_entries {
    uuid Id PK
    uuid BranchId FK
    uuid JournalPostingId FK
    uuid JournalVoucherLineId FK
    uuid ChartOfAccountId FK
    varchar(10) Side
    numeric(18,4) Amount
    varchar(150) Description
    uuid OrganizationId FK
  }
  chart_of_accounts ||--o{ chart_of_accounts : "ParentAccountId_Organiz~"
  chart_of_accounts ||--o{ journal_ledger_entries : "ChartOfAccountId_O~"
  journal_postings ||--o{ journal_ledger_entries : "JournalPostingId_Or~"
  journal_voucher_lines ||--o{ journal_ledger_entries : "JournalVoucher~"
  journal_vouchers ||--o{ journal_postings : "JournalVoucherId_Organiza~"
  chart_of_accounts ||--o{ journal_voucher_lines : "ChartOfAccountId_Or~"
  journal_vouchers ||--o{ journal_voucher_lines : "JournalVoucherId_Org~"
  journal_postings ||--o{ journal_vouchers : "ReversalOfPostingId_Organ~"
```

**Business flow**

```mermaid
flowchart TD
 A[Configure chart of accounts] --> B[Create accounting period]
 B --> C[Create journal voucher]
 C --> D[Add debit and credit lines]
 D --> E[Validate account and organization]
 E --> F{Debits equal credits?}
 F -- No --> G[Return validation errors]
 G --> D
 F -- Yes --> H{Period open?}
 H -- No --> I[Reject posting]
 H -- Yes --> J[Post voucher]
 J --> K[Create journal posting]
 K --> L[Write ledger entries]
 L --> M[Update reports and balances]
 M --> N{Reversal required?}
 N -- Yes --> O[Create reversal voucher and posting]
 N -- No --> P[Complete]
```

### 08. Payments & External Transaction Tracking

**Purpose:** Create an idempotent manual payment record → a different authorized staff member confirms or rejects it → optionally record a manual reconciliation reference. Provider requests, callback verification, statement comparison, and payment-related ledger posting are not implemented.

**ERD**

```mermaid
erDiagram
  payment_transactions {
    uuid Id PK
    uuid CustomerId FK
    uuid DepositAccountId FK
    varchar(30) Method
    numeric(18,4) Amount
    varchar(3) CurrencyCode
    varchar(50) Reference
    varchar(100) ProviderName
    varchar(200) ProviderReference
    varchar(200) CallbackKey
    uuid IdempotencyKey
    varchar(30) Status
    timestamptz RequestedAt
    uuid RequestedById
    timestamptz ResolvedAt
    uuid ResolvedById
    varchar(500) Notes
    varchar(500) RejectionReason
    boolean IsReconciled
    timestamptz ReconciledAt
    uuid ReconciledById
    varchar(200) ReconciliationReference
    uuid OrganizationId FK
  }
```

**Business flow**

```mermaid
flowchart TD
 A[Create manual payment record] --> B[Persist idempotency key]
 B --> C[Pending review]
 C --> D{Different authorized staff member}
 D -- Confirm --> E[Manually confirm record]
 D -- Reject --> F[Record rejection reason]
 E --> G{Reconciliation reference available?}
 G -- Yes --> H[Record manual reconciliation reference]
```

Provider requests and callbacks, verified payment state, statement comparison,
downstream business settlement, and ledger posting remain unsupported.

### 09. Employees, Attendance & Payroll

**Purpose:** Create employee and assign branch → maintain effective salary structure → record attendance → prepare payroll run for a period → calculate gross pay, deductions and net pay → submit and approve/resolution → execute payment and accounting posting.

**ERD**

```mermaid
erDiagram
  employees {
    uuid Id PK
    uuid BranchId FK
    varchar(30) EmployeeNumber
    varchar(200) DisplayName
    uuid UserId
    varchar(320) Email
    varchar(30) Phone
    date JoinedOn
    date SeparatedOn
    varchar(30) Status
    uuid OrganizationId FK
  }
  attendance_records {
    uuid Id PK
    uuid EmployeeId FK
    date WorkDate
    varchar(30) Status
    varchar(500) Notes
    uuid OrganizationId FK
  }
  salary_structures {
    uuid Id PK
    uuid EmployeeId FK
    numeric(18,4) BasicPay
    numeric(18,4) Allowances
    numeric(18,4) Deductions
    varchar(3) CurrencyCode
    date EffectiveFrom
    uuid OrganizationId FK
  }
  payroll_runs {
    uuid Id PK
    uuid BranchId FK
    varchar(50) Reference
    date PeriodStart
    date PeriodEnd
    varchar(30) Status
    numeric(18,4) GrossPay
    numeric(18,4) Deductions
    numeric(18,4) NetPay
    uuid SubmittedById
    timestamptz SubmittedAt
    uuid ResolvedById
    timestamptz ResolvedAt
    varchar(500) ResolutionNotes
    uuid IdempotencyKey
    uuid OrganizationId FK
  }
  employees ||--o{ attendance_records : "EmployeeId_OrganizationId"
  employees ||--o{ salary_structures : "EmployeeId_OrganizationId"
```

**Business flow**

```mermaid
flowchart TD
 A[Create employee] --> B[Assign branch and user if applicable]
 B --> C[Maintain salary structure]
 C --> D[Record attendance]
 D --> E[Create payroll run]
 E --> F[Calculate gross pay]
 F --> G[Calculate deductions and net pay]
 G --> H[Submit payroll]
 H --> I{Approved?}
 I -- No --> J[Return for correction]
 J --> E
 I -- Yes --> K[Resolve payroll run]
 K --> L[Execute salary payment]
 L --> M[Post payroll journal]
```

### 10. Inventory, Stock Locations & Suppliers

**Purpose:** Maintain item, location, and supplier masters; create approved quantity-only purchase orders; and track supplier receipts, issues, transfers, adjustments, and returns through an independently approved movement ledger. Partial order receipts reserve remaining order quantity while pending and only posted movements affect on-hand balances. Purchase orders and movements contain no prices; valuation and general-ledger postings remain deferred. The consolidated baseline includes these tables and has been applied to the configured local development database.

**ERD**

```mermaid
erDiagram
  inventory_items {
    uuid Id PK
    varchar(30) Code
    varchar(200) Name
    varchar(20) UnitCode
    varchar(30) ValuationMethod
    numeric(18,4) UnitCost
    numeric(18,4) ReorderLevel
    boolean IsActive
    uuid OrganizationId FK
  }
  stock_locations {
    uuid Id PK
    varchar(30) Code
    varchar(200) Name
    varchar(500) Address
    boolean IsActive
    uuid OrganizationId FK
  }
  suppliers {
    uuid Id PK
    varchar(30) Code
    varchar(200) Name
    varchar(200) ContactName
    varchar(30) Phone
    varchar(320) Email
    varchar(500) Address
    boolean IsActive
    uuid OrganizationId FK
  }
  inventory_purchase_orders {
    uuid Id PK
    uuid SupplierId FK
    uuid IdempotencyKey
    varchar(50) Reference
    varchar(500) Notes
    varchar(30) Status
    uuid RequestedById
    timestamptz RequestedAt
    timestamptz ResolvedAt
    uuid ResolvedById
    varchar(500) RejectionReason
    integer Revision
    uuid OrganizationId FK
  }
  inventory_purchase_order_lines {
    uuid Id PK
    uuid PurchaseOrderId FK
    uuid InventoryItemId FK
    numeric(18,4) Quantity
    uuid OrganizationId FK
  }
  inventory_stock_movements {
    uuid Id PK
    uuid InventoryItemId FK
    uuid SourceLocationId FK
    uuid DestinationLocationId FK
    uuid SupplierId FK
    uuid PurchaseOrderLineId FK
    varchar(30) Type
    numeric(18,4) Quantity
    uuid IdempotencyKey
    varchar(50) Reference
    varchar(200) ExternalReference
    varchar(500) Notes
    varchar(30) Status
    uuid RequestedById
    timestamptz RequestedAt
    timestamptz ResolvedAt
    uuid ResolvedById
    varchar(500) RejectionReason
    timestamptz PostedAt
    integer Revision
    uuid OrganizationId FK
  }
  suppliers ||--o{ inventory_purchase_orders : "SupplierId_OrganizationId"
  inventory_purchase_orders ||--|{ inventory_purchase_order_lines : "PurchaseOrderId_OrganizationId"
  inventory_items ||--o{ inventory_purchase_order_lines : "InventoryItemId_OrganizationId"
  inventory_purchase_order_lines ||--o{ inventory_stock_movements : "PurchaseOrderLineId_OrganizationId (optional)"
  inventory_items ||--o{ inventory_stock_movements : "InventoryItemId_OrganizationId"
  stock_locations ||--o{ inventory_stock_movements : "SourceLocationId_OrganizationId"
  stock_locations ||--o{ inventory_stock_movements : "DestinationLocationId_OrganizationId"
  suppliers ||--o{ inventory_stock_movements : "SupplierId_OrganizationId"
```

**Business flow**

```mermaid
flowchart TD
 A[Create inventory item] --> B[Configure unit, valuation method and reorder level]
 C[Create stock location] --> D[Assign operational location]
 E[Create supplier] --> F[Maintain supplier contact details]
 B --> G[Master data ready]
 D --> G
 F --> G
 G --> H{Choose quantity workflow}
 H --> I[Request purchase order]
 I --> J[Pending independent order approval]
 J --> K{Approve or reject order}
 K -- Reject --> L[Record reason; no receipt allowed]
 K -- Approve --> M[Select approved order line]
 M --> N[Request partial supplier receipt]
 N --> O[Pending movement approval; reserve quantity]
 O --> P{Approve or reject receipt}
 P -- Reject --> Q[Release reserved order quantity]
 P -- Approve --> R{Within ordered remainder?}
 R -- No --> S[Reject posting]
 R -- Yes --> T[Post quantity movement]
 H --> U[Request direct movement]
 U --> V[Pending independent movement approval]
 V --> W{Approve or reject movement}
 W -- Reject --> X[Record reason; no quantity change]
 W -- Approve --> Y{Would source stock become negative?}
 Y -- Yes --> Z[Reject posting; refresh balance]
 Y -- No --> AA[Post quantity movement]
 T --> AB[Recalculate on-hand quantity]
 AA --> AB
```

Direct supplier receipts remain available without a purchase order. Inventory
value is not calculated or posted. Organizations have a configured base
currency, but purchase orders and receipts do not capture transactional costs,
and cost treatment for receipts, adjustments, and returns is not approved.

### 11. Notifications, Audit & Platform Operations

**Purpose:** Configure notification templates → create queued message → deliver through channel → retry failed delivery using attempt and next-attempt metadata. Audit events capture actor, request, resource, action, status and change payload. EF migration history tracks applied schema migrations.

**ERD**

```mermaid
erDiagram
  notification_templates {
    uuid Id PK
    varchar(50) Code
    varchar(200) Name
    varchar(20) Channel
    varchar(200) Subject
    varchar(4000) Body
    boolean IsActive
    uuid OrganizationId FK
  }
  notification_messages {
    uuid Id PK
    uuid TemplateId FK
    varchar(20) Channel
    varchar(320) Recipient
    varchar(200) Subject
    varchar(4000) Body
    varchar(20) Status
    integer AttemptCount
    timestamptz NextAttemptAt
    timestamptz DeliveredAt
    varchar(200) ProviderReference
    varchar(1000) LastError
    uuid IdempotencyKey
    uuid OrganizationId FK
  }
  audit_events {
    uuid Id PK
    uuid ActorUserId
    varchar(200) ActorName
    varchar(12) HttpMethod
    varchar(500) RouteTemplate
    varchar(100) ResourceType
    varchar(100) ResourceId
    varchar(100) Action
    integer StatusCode
    varchar(64) IpAddress
    varchar(500) UserAgent
    text ChangesJson
    uuid OrganizationId
  }
  __EFMigrationsHistory {
    varchar(150) MigrationId PK
    varchar(32) ProductVersion
  }
  notification_templates ||--o{ notification_messages : "TemplateId_Org~"
```

**Business flow**

```mermaid
flowchart TD
 A[Business event occurs] --> B[Select notification template]
 B --> C[Create notification message]
 C --> D[Dispatch by channel]
 D --> E{Delivered?}
 E -- Yes --> F[Record provider reference and delivery time]
 E -- No --> G[Record error and increment attempts]
 G --> H{Retry allowed?}
 H -- Yes --> I[Schedule next attempt]
 I --> D
 H -- No --> J[Mark terminal failure]
 A --> K[Write audit event]
 K --> L[Retain actor, resource, action and changes]
```

## 3. Cross-module database relationships

The following relationships cross the module boundaries above. These are declared in the SQL dump; they show where the database explicitly connects business areas.

```mermaid
flowchart LR
  "Branch, Business Day & Teller Operations" --> "Customer, Membership & KYC"
  "Branch, Business Day & Teller Operations" --> "Employees, Attendance & Payroll"
  "Branch, Business Day & Teller Operations" --> "General Ledger & Accounting Control"
  "Branch, Business Day & Teller Operations" --> "Loan Origination & Repayment"
  "Branch, Business Day & Teller Operations" --> "Organization, Identity & Access"
  "Branch, Business Day & Teller Operations" --> "Savings & Deposit Accounts"
  "Customer, Membership & KYC" --> "Loan Origination & Repayment"
  "Customer, Membership & KYC" --> "Payments & External Transaction Tracking"
  "Customer, Membership & KYC" --> "Savings & Deposit Accounts"
  "Customer, Membership & KYC" --> "Share Capital"
  "General Ledger & Accounting Control" --> "Branch, Business Day & Teller Operations"
  "General Ledger & Accounting Control" --> "Savings & Deposit Accounts"
  "Organization, Identity & Access" --> "Branch, Business Day & Teller Operations"
  "Organization, Identity & Access" --> "Customer, Membership & KYC"
  "Organization, Identity & Access" --> "Employees, Attendance & Payroll"
  "Organization, Identity & Access" --> "General Ledger & Accounting Control"
  "Organization, Identity & Access" --> "Inventory, Stock Locations & Suppliers"
  "Organization, Identity & Access" --> "Loan Origination & Repayment"
  "Organization, Identity & Access" --> "Notifications, Audit & Platform Operations"
  "Organization, Identity & Access" --> "Payments & External Transaction Tracking"
  "Organization, Identity & Access" --> "Savings & Deposit Accounts"
  "Organization, Identity & Access" --> "Share Capital"
  "Savings & Deposit Accounts" --> "Payments & External Transaction Tracking"
```

## 4. Important schema observations

- **Organization scope:** `organizations` is the company boundary in this dump. Most operational tables carry `OrganizationId`; many child-to-parent FKs include both the entity ID and `OrganizationId`, helping prevent cross-organization references.
- **No tenant table in this dump:** this schema version contains `organizations` and organization-scoped records; the ERD does not introduce a tenant layer.
- **Membership:** `customers` is the customer/KYC profile; `membership_applications` tracks the request; `members` represents approved membership. Share subscriptions reference membership applications, not the `members` table.
- **Deposits:** deposit products and versioned policies are separated from customer deposit accounts. Cash transactions carry teller, cash-account, liability-account, idempotency, approval status, and optional journal posting references.
- **Loans:** the schema models loan applications, assessments, approvals, sanctions, disbursement records, schedules, installments, repayments, confirmations, collateral, guarantors, and restructuring. It does not contain a distinct `loan_accounts` table in this dump.
- **Accounting:** journal vouchers and lines are the preparation layer; journal postings and ledger entries are the posting/ledger layer. The dump contains an `accounting_periods` table and organization-scoped chart of accounts.
- **Inventory scope is partial:** the uploaded SQL dump contains inventory masters only. The consolidated EF Core baseline includes `inventory_stock_movements`, `inventory_purchase_orders`, and `inventory_purchase_order_lines` and has been applied to the local development database. The app derives on-hand quantity from posted movements. Valuation layers, currency-aware cost calculations, and general-ledger postings remain unimplemented.
- **Payment scope:** `payment_transactions` stores external/payment-channel transaction state and reconciliation metadata. Its presence alone does not establish provider callback verification or GL posting behavior.
- **Share capital scope:** products, versioned policies, subscriptions, and decision records are present; a separate share certificate/holding ledger, transfers, redemption transactions, and dividend distribution ledger are not visible in this dump.
- **Employee/payroll scope:** employees, attendance, salary structures, and payroll runs exist, but payroll detail lines and payroll-to-payment allocations are not present in this schema dump.

## 5. Suggested implementation / validation order

1. Organization, Identity & Access
2. Branch, Business Day & Teller Operations
3. Customer, Membership & KYC
4. General Ledger & Accounting Control (chart of accounts, periods, posting rules)
5. Share Capital
6. Savings & Deposit Accounts
7. Loan Origination & Repayment
8. Payments & External Transaction Tracking
9. Employees, Attendance & Payroll
10. Inventory, Stock Locations & Suppliers (quantity PO and stock flows delivered in code; valuation/GL deferred)
11. Notifications, Audit & Platform Operations

## 6. Critical integrity checks before production

- Enforce that every journal posting balances: total debit equals total credit, within the same organization and currency policy.
- Ensure posted journal vouchers and ledger entries are immutable; corrections should use reversal postings.
- Make idempotency keys unique within the intended organization and operation scope for payment, teller, deposit and repayment commands.
- Ensure organization-scoped unique keys exist for branch codes, customer/member numbers, account references, product codes and voucher references.
- Ensure all cross-entity relationships are organization-scoped, including user-to-organization/branch authorization and operational references.
- Add explicit transaction-level rules for deposit account status, loan installment allocation, repayment reversal, and teller cash reconciliation.
- Treat the business flow diagrams as design-level flow proposals; verify them against application services, domain events, API endpoints and authorization rules.

## 7. Table inventory by module

- **01. Organization, Identity & Access:** `organizations`, `organization_roles`, `organization_role_permissions`, `organization_user_assignments`, `organization_invitations`, `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `MfaEmailOtpChallenges`, `refresh_tokens`
- **02. Branch, Business Day & Teller Operations:** `branches`, `branch_business_days`, `teller_sessions`, `teller_cash_transfers`
- **03. Customer, Membership & KYC:** `customers`, `customer_addresses`, `customer_documents`, `customer_activities`, `customer_kyc_reviews`, `customer_related_parties`, `membership_applications`, `members`, `member_portal_accounts`
- **04. Share Capital:** `share_products`, `share_product_policy_versions`, `share_subscriptions`, `share_subscription_decision_records`
- **05. Savings & Deposit Accounts:** `deposit_products`, `deposit_product_policy_versions`, `deposit_accounts`, `deposit_account_opening_decisions`, `deposit_cash_transactions`
- **06. Loan Origination & Repayment:** `loan_products`, `loan_product_policy_versions`, `loan_applications`, `loan_eligibility_assessments`, `loan_application_approvals`, `loan_application_collateral`, `loan_application_guarantors`, `loan_application_sanctions`, `loan_application_disbursement_records`, `loan_application_repayment_schedules`, `loan_application_repayment_installments`, `loan_application_repayment_entries`, `loan_application_repayment_receipt_confirmations`, `loan_application_restructuring_requests`, `loan_application_restructuring_assessments`
- **07. General Ledger & Accounting Control:** `accounting_periods`, `chart_of_accounts`, `journal_vouchers`, `journal_voucher_lines`, `journal_postings`, `journal_ledger_entries`
- **08. Payments & External Transaction Tracking:** `payment_transactions`
- **09. Employees, Attendance & Payroll:** `employees`, `attendance_records`, `salary_structures`, `payroll_runs`
- **10. Inventory, Stock Locations & Suppliers:** dump contains `inventory_items`, `stock_locations`, `suppliers`; the consolidated baseline includes `inventory_stock_movements`, `inventory_purchase_orders`, `inventory_purchase_order_lines`
- **11. Notifications, Audit & Platform Operations:** `notification_templates`, `notification_messages`, `audit_events`, `__EFMigrationsHistory`

---

Generated from the uploaded SQL dump; proposed flow steps are labeled as inferred design guidance.