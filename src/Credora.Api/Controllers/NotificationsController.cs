using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Api.Notifications;
using Credora.Application.Abstractions;
using Credora.Domain.Notifications;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/notifications")]
public sealed class NotificationsController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    [HttpGet("templates")]
    [Authorize(Policy = PermissionCodes.NotificationsAccess)]
    public async Task<ActionResult<IReadOnlyList<NotificationTemplate>>> GetTemplates(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        return Ok(await db.NotificationTemplates.AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken));
    }

    [HttpPost("templates")]
    [Authorize(Policy = PermissionCodes.NotificationsManage)]
    public async Task<ActionResult<NotificationTemplate>> CreateTemplate(
        CreateNotificationTemplateRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        var subject = request.Subject.Trim();
        var body = request.Body.Trim();
        if (code.Length is < 2 or > 50 || name.Length is < 2 or > 200 ||
            subject.Length is < 1 or > 200 || body.Length is < 1 or > 4000 ||
            request.Channel != NotificationChannel.Email)
            return BadRequest("Enter valid template fields. Email is the only supported notification channel.");
        if (await db.NotificationTemplates.AnyAsync(x => x.Code == code, cancellationToken))
            return Conflict("A notification template with this code already exists in the organization.");

        var template = new NotificationTemplate
        {
            OrganizationId = organization.OrganizationId.Value,
            Code = code,
            Name = name,
            Channel = request.Channel,
            Subject = subject,
            Body = body
        };
        db.NotificationTemplates.Add(template);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(template);
    }

    [HttpGet("messages")]
    [Authorize(Policy = PermissionCodes.NotificationsAccess)]
    public async Task<ActionResult<IReadOnlyList<NotificationMessage>>> GetMessages(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        return Ok(await db.NotificationMessages.AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Take(500)
            .ToListAsync(cancellationToken));
    }

    [HttpPost("messages")]
    [Authorize(Policy = PermissionCodes.NotificationsManage)]
    public async Task<ActionResult<NotificationMessage>> Enqueue(
        EnqueueNotificationRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.IdempotencyKey == Guid.Empty ||
            request.Channel != NotificationChannel.Email ||
            request.Recipient?.Trim().Length is < 1 or > 320 ||
            !MailAddress.TryCreate(request.Recipient?.Trim(), out _) ||
            request.Subject.Trim().Length is < 1 or > 200 ||
            request.Body.Trim().Length is < 1 or > 4000)
            return BadRequest("Provide an idempotency key, recipient, subject, and body. Email is the only supported notification channel.");

        var existing = await db.NotificationMessages
            .SingleOrDefaultAsync(x => x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (existing is not null) return Ok(existing);

        if (request.TemplateId.HasValue)
        {
            var template = await db.NotificationTemplates.AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == request.TemplateId.Value && x.IsActive,
                    cancellationToken);
            if (template is null) return NotFound("The notification template was not found.");
            if (template.Channel != request.Channel)
                return BadRequest("The template channel must match the notification channel.");
        }

        var message = new NotificationMessage
        {
            OrganizationId = organization.OrganizationId.Value,
            TemplateId = request.TemplateId,
            Channel = request.Channel,
            Recipient = request.Recipient.Trim(),
            Subject = request.Subject.Trim(),
            Body = request.Body.Trim(),
            Status = NotificationDeliveryStatus.Pending,
            NextAttemptAt = DateTimeOffset.UtcNow,
            IdempotencyKey = request.IdempotencyKey,
            CreatedById = actor.UserId.Value
        };
        db.NotificationMessages.Add(message);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(message);
    }

    [HttpGet("messages/{id:guid}/attempts")]
    [Authorize(Policy = PermissionCodes.NotificationsAccess)]
    public async Task<ActionResult<IReadOnlyList<NotificationDeliveryAttemptResponse>>> GetAttempts(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!await db.NotificationMessages.AnyAsync(x => x.Id == id, cancellationToken))
            return NotFound();
        var attempts = await db.NotificationDeliveryAttempts.AsNoTracking()
            .Where(x => x.NotificationMessageId == id)
            .OrderBy(x => x.AttemptNumber)
            .ThenBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        return Ok(attempts.Select(x => new NotificationDeliveryAttemptResponse(
                x.Id,
                x.AttemptNumber,
                x.Outcome.ToString(),
                x.StartedAt,
                x.CompletedAt,
                x.ProviderReference,
                x.Error)).ToArray());
    }

    [HttpPost("messages/{id:guid}/retry")]
    [Authorize(Policy = PermissionCodes.NotificationsManage)]
    public async Task<ActionResult<NotificationMessage>> Retry(
        Guid id,
        CancellationToken cancellationToken)
    {
        var message = await db.NotificationMessages.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (message is null) return NotFound();
        if (message.Status != NotificationDeliveryStatus.Failed)
            return Conflict("Only a failed message can be retried.");
        if (message.DeliveryOutcomeUnknown)
            return Conflict("Verify the provider outcome before retrying this message.");
        if (message.AttemptCount >= NotificationRetrySchedule.MaximumAttempts)
            return Conflict("The automatic attempt limit has been reached.");

        message.Status = NotificationDeliveryStatus.Pending;
        message.NextAttemptAt = DateTimeOffset.UtcNow;
        message.LastError = null;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(message);
    }

    [HttpPost("messages/{id:guid}/resolve-outcome")]
    [Authorize(Policy = PermissionCodes.NotificationsManage)]
    public async Task<ActionResult<NotificationMessage>> ResolveOutcome(
        Guid id,
        ResolveNotificationOutcomeRequest request,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        var message = await db.NotificationMessages.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (message is null) return NotFound();
        if (message.Status != NotificationDeliveryStatus.Failed || !message.DeliveryOutcomeUnknown)
            return Conflict("Only a failed message with an unknown delivery outcome can be resolved.");
        if (request.ProviderReference is { } providerReference && providerReference.Trim().Length > 200)
            return BadRequest("Provider references cannot exceed 200 characters.");

        var now = DateTimeOffset.UtcNow;
        var resolution = new NotificationDeliveryAttempt
        {
            OrganizationId = message.OrganizationId,
            NotificationMessageId = message.Id,
            AttemptNumber = message.AttemptCount,
            Outcome = request.Delivered
                ? NotificationAttemptOutcome.ConfirmedDelivered
                : NotificationAttemptOutcome.ConfirmedNotDelivered,
            StartedAt = now,
            CompletedAt = now,
            ProviderReference = request.Delivered ? Normalize(request.ProviderReference) : null,
            Error = request.Delivered ? null : "Operator confirmed the provider did not deliver this message.",
            CreatedById = actor.UserId.Value
        };
        db.NotificationDeliveryAttempts.Add(resolution);
        message.DeliveryOutcomeUnknown = false;
        message.ProcessingStartedAt = null;
        message.NextAttemptAt = null;
        if (request.Delivered)
        {
            message.Status = NotificationDeliveryStatus.Sent;
            message.DeliveredAt = now;
            message.ProviderReference = resolution.ProviderReference;
            message.LastError = null;
        }
        else
        {
            message.Status = NotificationDeliveryStatus.Failed;
            message.LastError = resolution.Error;
        }

        await db.SaveChangesAsync(cancellationToken);
        return Ok(message);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
