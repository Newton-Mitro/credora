using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Infrastructure.Audit;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/audit")]
public sealed class AuditController(
    CredoraDbContext db,
    IOrganizationContext organization) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCodes.AuditRead)]
    public async Task<ActionResult<PagedResponse<AuditEventResponse>>> Get(
        [FromQuery] PaginationQuery pagination,
        [FromQuery] string? resourceType,
        [FromQuery] string? actor,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.AuditEvents.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(resourceType))
        {
            query = query.Where(x => x.ResourceType == resourceType.Trim());
        }
        if (!string.IsNullOrWhiteSpace(actor))
        {
            var search = actor.Trim();
            query = query.Where(x => x.ActorName.Contains(search));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .Select(x => new AuditEventRow(
                x.Id,
                x.ActorUserId,
                x.ActorName,
                x.HttpMethod,
                x.RouteTemplate,
                x.ResourceType,
                x.ResourceId,
                x.Action,
                x.StatusCode,
                x.IpAddress,
                x.UserAgent,
                x.ChangesJson,
                x.CreatedAt))
            .ToListAsync(cancellationToken);
        var events = rows.Select(x => new AuditEventResponse(
                x.Id,
                x.ActorUserId,
                x.ActorName,
                x.HttpMethod,
                x.RouteTemplate,
                x.ResourceType,
                x.ResourceId,
                x.Action,
                x.StatusCode,
                x.IpAddress,
                x.UserAgent,
                AuditChangeJson.Deserialize(x.ChangesJson),
                x.OccurredAt))
            .ToList();

        return Ok(new PagedResponse<AuditEventResponse>(
            events,
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    private sealed record AuditEventRow(
        Guid Id,
        Guid? ActorUserId,
        string ActorName,
        string HttpMethod,
        string RouteTemplate,
        string ResourceType,
        string? ResourceId,
        string Action,
        int StatusCode,
        string? IpAddress,
        string? UserAgent,
        string? ChangesJson,
        DateTimeOffset OccurredAt);
}
