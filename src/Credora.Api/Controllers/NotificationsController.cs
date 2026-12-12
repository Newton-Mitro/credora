using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Notifications;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
            !Enum.IsDefined(request.Channel))
            return BadRequest("Enter valid template code, name, subject, body, and channel.");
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
            !Enum.IsDefined(request.Channel) ||
            request.Recipient.Trim().Length is < 1 or > 320 ||
            request.Subject.Trim().Length is < 1 or > 200 ||
            request.Body.Trim().Length is < 1 or > 4000)
            return BadRequest("Provide an idempotency key, recipient, subject, and body.");

        var existing = await db.NotificationMessages
            .SingleOrDefaultAsync(x => x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (existing is not null) return Ok(existing);

        if (request.TemplateId.HasValue &&
            !await db.NotificationTemplates.AnyAsync(
                x => x.Id == request.TemplateId.Value && x.IsActive,
                cancellationToken))
            return NotFound("The notification template was not found.");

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

    [HttpPost("messages/{id:guid}/sent")]
    [Authorize(Policy = PermissionCodes.NotificationsManage)]
    public async Task<ActionResult<NotificationMessage>> MarkSent(
        Guid id,
        ResolveNotificationRequest request,
        CancellationToken cancellationToken)
    {
        var message = await db.NotificationMessages.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (message is null) return NotFound();
        if (message.Status != NotificationDeliveryStatus.Pending) return Conflict("Only a pending message can be marked sent.");
        message.Status = NotificationDeliveryStatus.Sent;
        message.AttemptCount++;
        message.DeliveredAt = DateTimeOffset.UtcNow;
        message.ProviderReference = Normalize(request.ProviderReference);
        message.LastError = null;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(message);
    }

    [HttpPost("messages/{id:guid}/failed")]
    [Authorize(Policy = PermissionCodes.NotificationsManage)]
    public async Task<ActionResult<NotificationMessage>> MarkFailed(
        Guid id,
        ResolveNotificationRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Error)) return BadRequest("A delivery error is required.");
        var message = await db.NotificationMessages.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (message is null) return NotFound();
        if (message.Status != NotificationDeliveryStatus.Pending) return Conflict("Only a pending message can be marked failed.");
        message.Status = NotificationDeliveryStatus.Failed;
        message.AttemptCount++;
        message.LastError = request.Error.Trim();
        message.NextAttemptAt = null;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(message);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
