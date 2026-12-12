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
    baseline_exists boolean;
BEGIN
    SELECT count(*) INTO applied_legacy_count
    FROM "__EFMigrationsHistory"
    WHERE "MigrationId" = ANY (legacy_ids);

    SELECT EXISTS (
        SELECT 1
        FROM "__EFMigrationsHistory"
        WHERE "MigrationId" = '20261212114953_ConsolidatedCredoraBaseline'
    ) INTO baseline_exists;

    IF baseline_exists AND applied_legacy_count = 0 THEN
        RAISE NOTICE 'The consolidated migration baseline is already recorded.';
    ELSIF NOT baseline_exists AND applied_legacy_count = 48 THEN
        DELETE FROM "__EFMigrationsHistory"
        WHERE "MigrationId" = ANY (legacy_ids);

        INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
        VALUES ('20261212114953_ConsolidatedCredoraBaseline', '10.0.1');
    ELSE
        RAISE EXCEPTION
            'Expected either all 48 legacy migrations or the consolidated baseline; found % legacy rows and baseline=%',
            applied_legacy_count,
            baseline_exists;
    END IF;
END
$baseline$;

COMMIT;
