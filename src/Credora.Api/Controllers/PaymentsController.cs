using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Payments;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/payments")]
public sealed class PaymentsController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.PaymentsAccess)]
    public async Task<ActionResult<PagedResponse<PaymentTransactionResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.PaymentTransactions.AsQueryable();
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.RequestedAt)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);
        return Ok(new PagedResponse<PaymentTransactionResponse>(
            items.Select(ToResponse).ToList(),
            pagination.Page,
            pagination.PageSize,
            total));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.PaymentsRecord)]
    public async Task<ActionResult<PaymentTransactionResponse>> Create(
        CreatePaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.IdempotencyKey == Guid.Empty ||
            request.CurrencyCode.Trim().Length != 3 ||
            string.IsNullOrWhiteSpace(request.CurrencyCode) ||
            !Enum.IsDefined(request.Method) ||
            !TryParseAmount(request.Amount, out var amount) ||
            amount <= 0)
        {
            return BadRequest("Enter a positive amount with at most four decimal places and a three-letter currency code.");
        }

        var existing = await db.PaymentTransactions
            .SingleOrDefaultAsync(x => x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            if (existing.RequestedById == actor.UserId.Value &&
                existing.Method == request.Method &&
                existing.Amount == amount &&
                existing.CurrencyCode == request.CurrencyCode.Trim().ToUpperInvariant())
                return Ok(ToResponse(existing));
            return Conflict("This payment request key has already been used.");
        }

        var payment = new PaymentTransaction
        {
            OrganizationId = organization.OrganizationId.Value,
            IdempotencyKey = request.IdempotencyKey,
            CustomerId = request.CustomerId,
            DepositAccountId = request.DepositAccountId,
            Method = request.Method,
            Amount = amount,
            CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant(),
            Reference = $"PAY-{Guid.NewGuid():N}".ToUpperInvariant(),
            ProviderName = NormalizeOptional(request.ProviderName),
            ProviderReference = NormalizeOptional(request.ProviderReference),
            CallbackKey = Guid.NewGuid().ToString("N"),
            Status = PaymentTransactionStatus.Pending,
            RequestedAt = DateTimeOffset.UtcNow,
            RequestedById = actor.UserId.Value,
            Notes = NormalizeOptional(request.Notes)
        };
        db.PaymentTransactions.Add(payment);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict("The payment could not be created. Retry with the same idempotency key or inspect the provider reference.");
        }
        return Ok(ToResponse(payment));
    }

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Policy = PermissionCodes.PaymentsConfirm)]
    public async Task<ActionResult<PaymentTransactionResponse>> Confirm(
        Guid id,
        ResolvePaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        var payment = await db.PaymentTransactions.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (payment is null) return NotFound();
        if (payment.Status != PaymentTransactionStatus.Pending)
            return Conflict("Only a pending payment can be confirmed.");
        if (payment.RequestedById == actor.UserId.Value)
            return Conflict("The staff member who recorded the payment cannot confirm it.");

        payment.Status = PaymentTransactionStatus.Confirmed;
        payment.ResolvedAt = DateTimeOffset.UtcNow;
        payment.ResolvedById = actor.UserId.Value;
        payment.Notes = NormalizeOptional(request.Notes) ?? payment.Notes;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(payment));
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = PermissionCodes.PaymentsConfirm)]
    public async Task<ActionResult<PaymentTransactionResponse>> Reject(
        Guid id,
        RejectPaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500)
            return BadRequest("A rejection reason is required and must be at most 500 characters.");

        var payment = await db.PaymentTransactions.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (payment is null) return NotFound();
        if (payment.Status != PaymentTransactionStatus.Pending)
            return Conflict("Only a pending payment can be rejected.");
        if (payment.RequestedById == actor.UserId.Value)
            return Conflict("The staff member who recorded the payment cannot reject it.");

        payment.Status = PaymentTransactionStatus.Rejected;
        payment.ResolvedAt = DateTimeOffset.UtcNow;
        payment.ResolvedById = actor.UserId.Value;
        payment.RejectionReason = request.Reason.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(payment));
    }

    [HttpPost("{id:guid}/reconcile")]
    [Authorize(Policy = PermissionCodes.PaymentsReconcile)]
    public async Task<ActionResult<PaymentTransactionResponse>> Reconcile(
        Guid id,
        ReconcilePaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.ReconciliationReference) ||
            request.ReconciliationReference.Trim().Length > 200)
            return BadRequest("A reconciliation reference is required and must be at most 200 characters.");

        var payment = await db.PaymentTransactions.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (payment is null) return NotFound();
        if (payment.Status != PaymentTransactionStatus.Confirmed)
            return Conflict("Only a confirmed payment can be reconciled.");
        if (payment.IsReconciled)
        {
            if (payment.ReconciledById == actor.UserId.Value &&
                payment.ReconciliationReference == request.ReconciliationReference.Trim())
                return Ok(ToResponse(payment));
            return Conflict("This payment is already reconciled with a different reference.");
        }

        payment.IsReconciled = true;
        payment.ReconciledAt = DateTimeOffset.UtcNow;
        payment.ReconciledById = actor.UserId.Value;
        payment.ReconciliationReference = request.ReconciliationReference.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(payment));
    }

    private static bool TryParseAmount(string value, out decimal amount)
    {
        amount = 0m;
        return decimal.TryParse(value, out amount) &&
               amount <= 99999999999999.9999m &&
               decimal.Round(amount, 4) == amount;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static PaymentTransactionResponse ToResponse(PaymentTransaction payment) =>
        new(
            payment.Id,
            payment.CustomerId,
            payment.DepositAccountId,
            payment.Method,
            payment.Amount.ToString("0.0####", System.Globalization.CultureInfo.InvariantCulture),
            payment.CurrencyCode,
            payment.Reference,
            payment.ProviderName,
            payment.ProviderReference,
            payment.CallbackKey,
            payment.Status,
            payment.RequestedAt,
            payment.RequestedById,
            payment.ResolvedAt,
            payment.ResolvedById,
            payment.Notes,
            payment.RejectionReason,
            payment.IsReconciled,
            payment.ReconciledAt,
            payment.ReconciledById,
            payment.ReconciliationReference);
}
