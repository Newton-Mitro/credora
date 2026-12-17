namespace Credora.Domain.Loans;

public sealed record LoanAmortizationInstallment(
    int InstallmentNumber,
    DateOnly DueDate,
    decimal PrincipalAmount,
    decimal InterestAmount);

public sealed record LoanAmortizationResult(
    decimal TotalPrincipal,
    decimal TotalInterest,
    IReadOnlyList<LoanAmortizationInstallment> Installments);

public static class LoanAmortizationCalculator
{
    private const int MaximumInstallmentCount = 5200;

    public static decimal CalculateProcessingFee(decimal principal, decimal feePercent)
    {
        if (principal <= 0 ||
            decimal.Round(principal, 4) != principal ||
            feePercent is < 0m or > 100m)
        {
            throw new InvalidOperationException("The processing fee inputs are invalid.");
        }

        return decimal.Round(principal * feePercent / 100m, 4, MidpointRounding.AwayFromZero);
    }

    public static LoanAmortizationResult Calculate(
        decimal principal,
        int termMonths,
        LoanProductPolicyVersion policy,
        DateOnly disbursementDate)
    {
        if (principal <= 0 ||
            decimal.Round(principal, 4) != principal ||
            disbursementDate == default)
        {
            throw new InvalidOperationException("The disbursed principal and date are invalid.");
        }

        policy.ValidateSanctionTerm(termMonths);
        var annualRatePercent = policy.AnnualRatePercent!.Value;
        var calculationMethod = policy.InterestCalculationMethod!.Value;
        var frequency = policy.RepaymentFrequency!.Value;
        var (periodsPerYear, periodDays) = frequency switch
        {
            LoanRepaymentFrequency.Weekly => (52, 7),
            LoanRepaymentFrequency.Fortnightly => (26, 14),
            LoanRepaymentFrequency.Monthly => (12, 0),
            _ => throw new InvalidOperationException("The repayment frequency is invalid.")
        };
        var installmentCountLong = frequency == LoanRepaymentFrequency.Monthly
            ? termMonths
            : ((long)termMonths * periodsPerYear + 11) / 12;
        if (installmentCountLong is < 1 or > MaximumInstallmentCount)
        {
            throw new InvalidOperationException(
                $"The term produces an unsupported number of installments; the limit is {MaximumInstallmentCount}.");
        }

        var installmentCount = (int)installmentCountLong;
        var periodicRate = annualRatePercent / 100m / periodsPerYear;
        var flatTotalInterest = decimal.Round(
            principal * annualRatePercent / 100m * termMonths / 12m,
            4,
            MidpointRounding.AwayFromZero);
        var reducingPayment = calculationMethod == LoanInterestCalculationMethod.ReducingBalance
            ? CalculateReducingPayment(principal, periodicRate, installmentCount)
            : 0m;
        var regularPrincipal = decimal.Round(
            principal / installmentCount,
            4,
            MidpointRounding.AwayFromZero);
        if (regularPrincipal <= 0)
        {
            throw new InvalidOperationException("The disbursed amount is too small for this repayment frequency and term.");
        }

        var installments = new List<LoanAmortizationInstallment>(installmentCount);
        var remainingPrincipal = principal;
        var remainingFlatInterest = flatTotalInterest;
        for (var index = 0; index < installmentCount; index++)
        {
            var isLast = index == installmentCount - 1;
            var interest = calculationMethod switch
            {
                LoanInterestCalculationMethod.Flat => isLast
                    ? remainingFlatInterest
                    : decimal.Round(flatTotalInterest / installmentCount, 4, MidpointRounding.AwayFromZero),
                LoanInterestCalculationMethod.ReducingBalance => decimal.Round(
                    remainingPrincipal * periodicRate,
                    4,
                    MidpointRounding.AwayFromZero),
                _ => throw new InvalidOperationException("The interest calculation method is invalid.")
            };
            var principalAmount = calculationMethod == LoanInterestCalculationMethod.Flat
                ? (isLast ? remainingPrincipal : regularPrincipal)
                : (isLast
                    ? remainingPrincipal
                    : decimal.Min(remainingPrincipal, decimal.Round(
                        reducingPayment - interest,
                        4,
                        MidpointRounding.AwayFromZero)));
            if (principalAmount <= 0 || interest < 0)
            {
                throw new InvalidOperationException("The configured policy does not produce positive installments.");
            }

            var dueDate = frequency == LoanRepaymentFrequency.Monthly
                ? disbursementDate.AddMonths(index + 1)
                : disbursementDate.AddDays((index + 1) * periodDays);
            installments.Add(new LoanAmortizationInstallment(
                index + 1,
                dueDate,
                principalAmount,
                interest));
            remainingPrincipal = decimal.Round(remainingPrincipal - principalAmount, 4);
            remainingFlatInterest = decimal.Round(remainingFlatInterest - interest, 4);
        }

        return new LoanAmortizationResult(
            principal,
            installments.Sum(x => x.InterestAmount),
            installments);
    }

    private static decimal CalculateReducingPayment(
        decimal principal,
        decimal periodicRate,
        int installmentCount)
    {
        if (periodicRate == 0)
        {
            return decimal.Round(principal / installmentCount, 4, MidpointRounding.AwayFromZero);
        }

        var discountFactor = (decimal)Math.Pow(
            1d + (double)periodicRate,
            -installmentCount);
        var denominator = 1m - discountFactor;
        if (denominator <= 0)
        {
            throw new InvalidOperationException("The configured rate and term cannot produce a stable installment amount.");
        }

        return decimal.Round(
            principal * periodicRate / denominator,
            4,
            MidpointRounding.AwayFromZero);
    }
}
