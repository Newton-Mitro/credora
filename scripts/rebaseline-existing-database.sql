BEGIN;

LOCK TABLE "__EFMigrationsHistory" IN ACCESS EXCLUSIVE MODE;

DO $baseline$
DECLARE
    legacy_ids text[] := ARRAY[
        '20261209082439_InitialCredoraSchema',
        '20261209085022_AddOrganizationInvitations',
        '20261209091711_AddCustomerRelatedParties',
        '20261209093226_AddCustomerDocuments',
        '20261209093902_AddMembershipApplicationReview',
        '20261209094331_AddCustomerActivityHistory',
        '20261209095446_AddShareProductCatalog',
        '20261209095944_AddDepositProductCatalog',
        '20261209101057_AddLoanProductCatalog',
        '20261209101719_AddLoanApplicationDrafts',
        '20261209102251_SubmitLoanApplicationForEligibilityReview',
        '20261209102750_RecordManualLoanEligibilityAssessments',
        '20261209103437_RecordManualLoanApprovalDecisions',
        '20261209104139_RecordLoanApplicationGuarantorsAndCollateral',
        '20261209104959_RecordManualLoanSanction',
        '20261209105430_RecordManualLoanDisbursementRecord',
        '20261209110005_RecordManualLoanRepaymentSchedule',
        '20261209110715_RecordManualLoanRepaymentEntries',
        '20261209112518_ConfirmStaffRecordedLoanReceipt',
        '20261209113343_RecordLoanRestructuringRequests',
        '20261210063236_AddAccountEmailOtpFallback',
        '20261210083721_AddLoanProductPolicyFields',
        '20261210084244_AddDepositProductPolicyFields',
        '20261210084514_AddShareProductPolicyFields',
        '20261210084806_AddLoanProductPolicyVersions',
        '20261210085313_AddDepositAndSharePolicyVersions',
        '20261210091008_AddDepositAccounts',
        '20261210093908_AddMembershipShareSubscriptions',
        '20261210103045_AddOrganizationChartOfAccounts',
        '20261210104211_RecordDraftJournalVouchers',
        '20261210104948_ConfigureAccountingPeriods',
        '20261210105348_PostJournalVouchersToLedger',
        '20261210112940_AddJournalVoucherReversals',
        '20261210114858_AddBranchBusinessDays',
        '20261210115241_AddTellerSessions',
        '20261210115558_AddTellerSessionCashReconciliation',
        '20261210120206_AddTellerCashTransfers',
        '20261210120535_AddBranchBusinessDayCashReconciliation',
        '20261210120740_AddBranchBusinessDayVarianceAcknowledgement',
        '20261210123030_RecordTellerDepositCashTransactions',
        '20261212103055_AddPaymentReconciliationFoundation',
        '20261212103307_AddPaymentOrganizationForeignKeys',
        '20261212103503_AddInventoryFoundation',
        '20261212103746_AddHRPayrollFoundation',
        '20261212103821_FixPayrollCreatorAuditType',
        '20261212104156_AddNotificationFoundation',
        '20261212104602_AddMemberPortalFoundation',
        '20261212112830_AddOrganizationStaffSeatLimit'
    ];
    applied_legacy_count integer;
    prior_migration_ids text[] := ARRAY[
        '20261217052232_AddPayrollRunSalarySnapshot',
        '20261217053604_AddNotificationDeliveryAttempts',
        '20261217055752_AddInventoryStockMovement',
        '20261217060842_AddInventoryPurchaseOrders'
    ];
    previous_current_migration_ids text[] := ARRAY[
        '20261230063454_InitialSchema',
        '20261230101917_AccountBackedLoanCollateral',
        '20261231070220_EmployeeLeaveHalfDay',
        '20261231071052_ItemizedSalaryComponents'
    ];
    prior_migration_count integer;
    previous_current_migration_count integer;
    history_count integer;
    prior_baseline_exists boolean;
    current_baseline_exists boolean;
BEGIN
    SELECT count(*) INTO applied_legacy_count
    FROM "__EFMigrationsHistory"
    WHERE "MigrationId" = ANY (legacy_ids);

    SELECT count(*) INTO prior_migration_count
    FROM "__EFMigrationsHistory"
    WHERE "MigrationId" = ANY (prior_migration_ids);

    SELECT count(*) INTO previous_current_migration_count
    FROM "__EFMigrationsHistory"
    WHERE "MigrationId" = ANY (previous_current_migration_ids);

    SELECT count(*) INTO history_count
    FROM "__EFMigrationsHistory";

    SELECT EXISTS (
        SELECT 1
        FROM "__EFMigrationsHistory"
        WHERE "MigrationId" = '20261214092712_ConsolidatedCredoraBaseline'
    ) INTO prior_baseline_exists;

    SELECT EXISTS (
        SELECT 1
        FROM "__EFMigrationsHistory"
        WHERE "MigrationId" = '20261231082426_ConsolidatedCredoraBaseline'
    ) INTO current_baseline_exists;

    IF current_baseline_exists AND history_count = 1 THEN
        RAISE NOTICE 'The current consolidated migration baseline is already recorded.';
    ELSIF history_count = 4
        AND previous_current_migration_count = 4
        AND applied_legacy_count = 0
        AND prior_migration_count = 0
        AND NOT prior_baseline_exists
        AND NOT current_baseline_exists THEN
        DELETE FROM "__EFMigrationsHistory"
        WHERE "MigrationId" = ANY (previous_current_migration_ids);

        INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
        VALUES ('20261231082426_ConsolidatedCredoraBaseline', '10.0.1');

        RAISE NOTICE 'The previous four-migration history was consolidated without changing schema or application data.';
    ELSIF history_count = 48
        AND applied_legacy_count = 48
        AND prior_migration_count = 0
        AND NOT prior_baseline_exists
        AND NOT current_baseline_exists THEN
        DELETE FROM "__EFMigrationsHistory"
        WHERE "MigrationId" = ANY (legacy_ids);

        INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
        VALUES ('20261214092712_ConsolidatedCredoraBaseline', '10.0.1');

        RAISE NOTICE 'Legacy migration history recorded as the pre-squash baseline. Apply its four follow-on migrations, then run this script again.';
    ELSIF history_count = 5
        AND applied_legacy_count = 0
        AND prior_migration_count = 4
        AND prior_baseline_exists
        AND NOT current_baseline_exists THEN
        DELETE FROM "__EFMigrationsHistory"
        WHERE "MigrationId" = '20261214092712_ConsolidatedCredoraBaseline'
            OR "MigrationId" = ANY (prior_migration_ids);

        INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
        VALUES ('20261217070558_ConsolidatedCredoraBaseline', '10.0.1');

        RAISE NOTICE 'The pre-squash migration history was consolidated.';
    ELSE
        RAISE EXCEPTION
            'Expected all 48 legacy migrations, the pre-squash baseline plus all four follow-on migrations, the previous four-migration history, or the current baseline; found % legacy rows, % prior follow-on rows, % previous current rows, % total rows, prior baseline=%, current baseline=%',
            applied_legacy_count,
            prior_migration_count,
            previous_current_migration_count,
            history_count,
            prior_baseline_exists,
            current_baseline_exists;
    END IF;
END
$baseline$;

COMMIT;
