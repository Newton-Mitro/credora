# Credora

Credora is a multi-organization co-operative credit-union management platform.

## Projects

- `src/Credora.Api` - ASP.NET Core Web API
- `src/Credora.Application` - use cases and application contracts
- `src/Credora.Domain` - organization, customer, membership, share, and shared domain models
- `src/Credora.Infrastructure` - EF Core/PostgreSQL persistence
- `staff-portal` - Angular 22 staff portal styled with Tailwind CSS 4 utilities
- `tests/Credora.Tests` - automated tests

## Local development

Requirements: .NET 10 SDK, Node.js 22+, npm, native PostgreSQL, and ClamAV for
customer document uploads and downloads.

```bash
dotnet build Credora.slnx
dotnet run --project src/Credora.Api
cd staff-portal && npm start
```

For local development, start ClamAV on the API's default loopback address:

```bash
docker run --detach --name credora-documents-clamav --restart unless-stopped \
  -p 127.0.0.1:3310:3310 clamav/clamav:stable
```

The scanner must finish initializing before document uploads and downloads are
available. Stop it with `docker stop credora-documents-clamav`.

Configure the PostgreSQL connection in `src/Credora.Api/appsettings.Development.json`
or through the `ConnectionStrings__Credora` environment variable.

Production requires secrets to be supplied through environment variables or a
managed secret store. Do not commit database passwords or signing keys:

```text
Authentication__SigningKey
Authentication__DataProtectionKeysPath
ConnectionStrings__Credora
Bootstrap__PlatformAdministrator__Email
Bootstrap__PlatformAdministrator__Password
Email__Smtp__Host
Email__Smtp__Port
Email__Smtp__EnableStartTls
Email__Smtp__Username
Email__Smtp__Password
Email__Smtp__FromAddress
Email__Smtp__FromName
Email__Smtp__VerificationBaseUrl
```

Before controlled production rollout, run:

```bash
./scripts/go-live-verify.sh
```

Non-development deployments fail startup without a signing key of at least 32
UTF-8 bytes and persist Data Protection keys at the configured path so refresh
tokens and authenticator secrets remain valid across API restarts.

In Development, outgoing email is written to `src/Credora.Api/Logs/emails.log`
instead of being sent. This covers organization invitations and MFA sign-in
codes. The log contains sensitive invitation links and temporary login codes;
do not use this delivery mode with real recipient data. Outside Development,
the API uses SMTP configuration.

EF Core migrations are under `src/Credora.Infrastructure/Migrations`. Apply them only
to an explicitly prepared database:

```bash
dotnet ef database update \
  --project src/Credora.Infrastructure/Credora.Infrastructure.csproj \
  --startup-project src/Credora.Api/Credora.Api.csproj
```

The migration set is consolidated into one current-schema baseline. Fresh
databases can use the normal update command above. Before switching an existing
database with the original 48-migration history, apply those migrations using
the legacy application version and take a backup. Run
`scripts/rebaseline-existing-database.sql` once to record the pre-squash
baseline, then use the pre-squash application version to apply its four
follow-on migrations. Run the script again to replace that five-migration
history with the current baseline. In both steps, the script changes only
`__EFMigrationsHistory`; it does not alter schema or application data, and it
refuses partial histories. Then run the normal database update command with
the current application version to apply any follow-on migrations. The local
database was refreshed from the current baseline and updated with the default
role-permission migration. Default staff roles and the starter chart of
accounts are created by the organization-creation flow, not by migrations.
The baseline downgrade drops the complete schema; do not migrate a data-bearing
database to migration `0`.

Run the release verification suite with:

```bash
./scripts/release-verify.sh
```

The API exposes `/health` for process liveness and `/health/ready` for database
readiness. The readiness endpoint performs a real PostgreSQL connection check.

PostgreSQL backups use `pg_dump` custom-format archives and restore with
`pg_restore`. Supply connection settings through standard `PGHOST`, `PGPORT`,
`PGDATABASE`, `PGUSER`, and `PGPASSWORD` environment variables:

```bash
PGDATABASE=credora ./scripts/backup-postgres.sh ./backups

CONFIRM_RESTORE_DATABASE=credora \
PGDATABASE=credora \
./scripts/restore-postgres.sh /absolute/path/to/credora.dump
```

The restore script is intentionally destructive and requires an exact database-name
confirmation. Back up the customer-document filesystem separately; document
metadata and file contents have independent retention paths.

### PostgreSQL workflow integration test

The opt-in integration test exercises purchase-order approval, partial receipt,
over-receipt prevention, organization isolation, and notification-attempt
persistence using a PostgreSQL schema and a fake email provider. It does not
send email. Set `CREDORA_TEST_CONNECTION` through a local secret store or
environment variable to a dedicated test database whose name includes `test`.
The test creates and drops a uniquely named `credora_it_*` schema and requires
permission to create schemas. To use a disposable local development database
whose name does not include `test`, explicitly set
`CREDORA_TEST_ALLOW_SHARED_DATABASE_SCHEMA=1`; do not use a production database.
Without `CREDORA_TEST_CONNECTION`, the test is skipped.

```bash
dotnet test tests/Credora.Tests/Credora.Tests.csproj \
  --filter 'FullyQualifiedName~PostgreSqlWorkflowIntegrationTests'
```

Generate a reviewable, idempotent migration script before an approved production
deployment:

```bash
./scripts/generate-migration-script.sh ./backups/credora-migration.sql
```

Organization-scoped API requests must include `X-Organization-Id`. Public organization
registration remains closed in this foundation phase.

### Organization owners and staff access

Platform administrators create organizations, set each organization's total
staff-seat limit, configure the reserved **Owner** role's permissions for each
organization, and invite its owner. New organizations start with all
organization permissions selected for the owner; platform administrators can
change that selection from **Invite owner** at any time. Owner permissions
apply to current and future owners and cannot be assigned or edited by staff.
Organization owners invite their own staff, create and edit staff roles, and
manage staff assignments within their organization. Organization-scoped access
administration requires the active organization context and the
`organization.staff.manage` permission.
Staff can hold multiple organization roles at once. Their permissions are
combined, while their optional branch assignment remains shared across those
roles. The reserved **Owner** role remains exclusive and cannot be combined
with staff roles. New invitations start with one role; additional roles can be
assigned after the invitee accepts from the staff assignments page.

New organizations receive editable **Branch Manager**, **Teller / Cashier**,
**Loan Officer**, **Accountant**, **HR Officer**, and **Read-only Auditor**
roles during organization creation, plus separate **Maker** and **Checker**
roles for workflows with approval steps. Existing organizations are not
backfilled automatically, and roles are not assigned automatically. Assign a
different staff member to Maker and Checker: transaction-level checks prevent
the person who creates or submits a request from approving it. The pair uses
separate permissions for customer KYC, deposit and teller transactions,
membership, loans, journal vouchers, payments, payroll, and inventory
approvals; older combined permissions remain supported for existing roles.
The branch manager preset can transfer teller sessions; tellers can read and
record payments; loan officers can record repayment schedules and restructuring
requests; and auditors can export reports. Existing preset roles receive these
grants additively; custom roles and configured owner permissions are unchanged.

New organizations also receive a cooperative starter chart of accounts with
standard asset, liability, equity, income, and expense groups, including
member deposits, share capital, and loan accounts during organization creation.
Existing organizations are not backfilled automatically.

Seat usage is the total of active assignments for active users with verified
email and pending invitations. The owner's active assignment or pending invite
consumes one seat. Invitations reserve seats; expired or revoked invitations
and disabled assignments do not. The platform administrator can adjust the
limit at any time. New organizations default to 10 seats, and the baseline
schema applies the same default when no value is supplied.

Index endpoints use `/paged?page=1&pageSize=25` and return `items`, `page`,
`pageSize`, `totalCount`, and `totalPages`. Page sizes are limited to 100;
customer pages also accept a server-side `search` query. Existing unpaged list
endpoints remain available for workflows that need complete selector data.

The staff portal's **Insights → Reports** page shows organization activity
totals and posted-ledger balance health, links to financial statements, trial
balance, account balances, and general ledger reports when the user's role
allows them, and supports a date-filtered CSV trial-balance export for users
with report-export permission.

### Authenticator MFA

MFA is an optional account-level security feature managed centrally by the
authentication API at `/api/v1/auth/mfa`. It is independent of organization,
branch, and application access, so the same TOTP setup can be used across
Credora clients. TOTP follows RFC 6238 and does not depend on a vendor-specific
authenticator integration. The six-digit, 30-second codes work with apps such
as Google Authenticator, Microsoft Authenticator, 2FAS, and Proton
Authenticator. The staff portal's **Account → Security** page supports
recovery codes and account-level disablement. It generates the standard
`otpauth://` QR code locally in the browser and retains a manual setup-key
option. At sign-in, enrolled users provide a current authenticator code or an
unused recovery code after their password. They may separately opt in to email
OTP as a lower-security fallback, sent only to their verified account email.
Email codes are single-use, expire after 10 minutes, and are limited to five
sends per hour with a 60-second resend delay. Setup and fallback changes
require password and second-factor confirmation; MFA changes revoke refresh
sessions.
Access tokens distinguish password-only sessions (`amr=pwd`) from
TOTP/recovery-verified sessions (`amr=mfa`) and email-fallback sessions
(`amr=email_otp`). Sensitive API policies can require `amr=mfa` to reject the
lower-assurance email fallback.

Staff can update their display name and JPEG/PNG profile photo, change their
email after verifying the new address, and change their password from
**Account → My profile**. Email and password changes require the current
password; the old email remains active until verification. Email confirmation
and password changes revoke refresh sessions. Profile photos are scanned,
limited to 3 MiB, and stored privately under the configured customer-document
storage root.

Authenticator secrets are protected in the Identity token store using ASP.NET
Core Data Protection. Keep the Data Protection key ring stable and private
across restarts and API instances. Configure a persistent key directory through
`Authentication__DataProtectionKeysPath`; all instances that need to read
stored authenticator secrets must share the same protected key ring.

### Customer document storage

Customer documents are stored outside the web root on the local filesystem. The API
accepts PDF, JPEG, and PNG files up to 3 MiB and requires ClamAV (`clamd`) to be
reachable for both upload and download. Scanning is fail-closed: if the scanner is
unavailable, uploads are not stored and downloads are not served. Keep `clamd` on a
trusted local/private interface; its TCP protocol is not authenticated or encrypted.

Configure storage and scanner settings through environment variables:

```text
CustomerDocuments__Local__RootPath=/var/lib/credora/customer-documents
CustomerDocuments__ClamAv__Host=127.0.0.1
CustomerDocuments__ClamAv__Port=3310
CustomerDocuments__ClamAv__TimeoutSeconds=15
```

The default storage path is under the current user's local application data
directory. Back up this directory alongside the PostgreSQL database; the database
stores document metadata, while file contents remain on the API host.

### Customer activity history

The customer profile shows the latest 100 organization-scoped events, including
profile creation, address and related-person changes, KYC decisions, document
uploads/downloads, and membership application lifecycle decisions. Events record
the acting staff account and timestamp where available. History starts when the
activity migration is applied; earlier actions are not backfilled.

### Share product catalog

Share products are configured per organization with a unique code, name, share
class, and positive unit denomination (up to four decimal places). The currency
is captured from the organization when the product is created. A product can be
edited or deactivated; inactive products remain in the catalog.

Minimum subscription amounts, purchases, share accounts, and membership
activation are not implemented. Define the applicable share terms before adding
those workflows.

### Deposit product catalog

The organization-scoped catalog supports savings, special, fixed-deposit,
recurring-deposit, monthly-savings, and double-deposit product categories. Products have a
unique organization code, name, category, captured organization currency, and
active status. Interest rates, terms, fees, account opening, and deposit
transactions are not implemented; these require approved product rules.

### Loan product catalog

The organization-scoped catalog supports general, personal, SME, education,
emergency, and business loan categories. Products have a unique organization
code, name, category, captured organization currency, and active status.
Interest, limits, collateral requirements, actual disbursements, and collections
are not implemented pending approved lending rules. Staff can record a single
manual disbursement entry and a manually entered principal-only repayment
schedule for tracking; neither operation transfers funds, calculates interest
or fees, collects payments, or posts to the ledger. Staff can also record
manual installment repayment entries for tracking, but those entries do not
confirm receipt, process funds, or post to the ledger.

Loan application intake currently creates editable drafts for existing
organization customers against active loan products. Drafts record a positive
requested amount (up to four decimal places), product currency, and optional
purpose. Submitted applications support a manual eligibility decision of
Eligible, Not eligible, or More information required. Review notes and reviewer
attribution are retained in an append-only history; the creator and submitter
cannot assess the application. More-information requests can be reassessed.
An eligible application can receive one manual approve/decline decision with
required notes. The approver must differ from the creator, submitter, and every
eligibility reviewer. Approval records no amount or lending terms and does not
itself sanction or disburse the loan. A separately authorized staff member can
record one manual sanction after approval, with a positive amount no greater
than the requested amount in the application currency and required notes. The
creator, submitter, eligibility reviewers, and approver cannot sanction. No
interest or fees are recorded or calculated. After
sanction, a separate staff member can record one positive amount no greater
than the sanction, with required notes. This append-only entry is for tracking
only: it does not transfer funds, confirm payment, or post to the ledger. The
creator, submitter, eligibility reviewers, approver, and sanctioner cannot
record it. No automated KYC or lending criteria are enforced. While an
application is eligible and before the approval decision,
staff can record guarantors linked to other organization customers and
descriptive collateral details with an optional organization-customer owner.
These records do not establish a guarantee, valuation, ownership, enforceability,
eligibility, or security interest.
After a disbursement entry, a separate staff member can record one immutable
principal-only schedule. Installment dates must be chronological, amounts
positive, and their total must equal the recorded amount; this does not create
interest, fees, payment collection, or ledger activity.
Separate staff can record multiple partial repayment entries against a
scheduled installment, capped at its remaining principal. Entries require a
payment date and notes, are idempotent on retry, and do not confirm receipt or
collect or post funds. The recorder must be distinct from the prior application
workflow actors. Installment due dates and unconfirmed tracking entries remain
visible for review, but unconfirmed entries do not reduce confirmed receipts
or determine overdue status.
Another separately authorized staff member can add an immutable receipt
confirmation to a tracking entry with required evidence notes; the entry
recorder and prior application workflow actors cannot confirm it. An
unconfirmed tracking entry does not reduce the confirmed receipt balance.
Installments become overdue on the calendar day after their due date when
confirmed receipts do not cover the scheduled principal (zero-day grace
period, compared with the staff portal's local calendar date). These manual
confirmations are staff attestations; no external payment source is connected.
They do not process or transfer funds or post to the ledger. Penalties are not
applied.
After a repayment schedule exists, separately authorized staff can record
multiple restructuring requests with required notes. Another staff member can
add one required-note assessment to each request. Request and assessment
histories are append-only and idempotent where applicable; they do not approve
a restructuring, replace the schedule, change balances or loan status, or
calculate interest or fees. Operational restructuring is not implemented.
