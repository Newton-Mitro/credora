using Credora.Application.Abstractions;
using Credora.Domain.Audit;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Audit;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Audit;

public sealed class AuditMiddleware(
    RequestDelegate next,
    IServiceScopeFactory scopeFactory,
    ILogger<AuditMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);

        if (!IsMutatingRequest(context.Request.Method) ||
            !context.Request.Path.StartsWithSegments("/api/v1") ||
            context.Response.StatusCode < 200 ||
            context.Response.StatusCode >= 300 ||
            context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var sub = context.User.FindFirst("sub")?.Value;
        var org = context.User.FindFirst("organization_id")?.Value;
        if (!Guid.TryParse(sub, out var actorId) || !Guid.TryParse(org, out var organizationId))
        {
            return;
        }

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<CredoraDbContext>();
            var requestContext = scope.ServiceProvider.GetRequiredService<RequestOrganizationContext>();
            requestContext.SetOrganization(organizationId);
            var actorName = await db.Users.AsNoTracking()
                .Where(x => x.Id == actorId)
                .Select(x => x.DisplayName)
                .FirstOrDefaultAsync();
            var changesJson = context.RequestServices
                .GetRequiredService<AuditChangeRecorder>()
                .GetChangesJson();

            var segments = context.Request.Path.Value?
                .Split('/', StringSplitOptions.RemoveEmptyEntries);
            var apiIndex = Array.FindIndex(segments ?? [], x => x.Equals("api", StringComparison.OrdinalIgnoreCase));
            var resourceSegments = apiIndex >= 0 &&
                                   segments != null &&
                                   segments.Length > apiIndex + 2
                ? segments.Skip(apiIndex + 2).ToArray()
                : Array.Empty<string>();
            var resourceType = resourceSegments.FirstOrDefault() ?? "api";
            var resourceId = resourceSegments.Skip(1).FirstOrDefault(x =>
                Guid.TryParse(x, out _));

            var userAgent = context.Request.Headers.UserAgent.ToString();
            db.AuditEvents.Add(new AuditEvent
            {
                OrganizationId = organizationId,
                ActorUserId = actorId,
                CreatedById = actorId,
                ActorName = string.IsNullOrWhiteSpace(actorName) ? "Unknown staff" : actorName,
                HttpMethod = context.Request.Method,
                RouteTemplate = context.Request.Path.Value ?? "/",
                ResourceType = resourceType,
                ResourceId = resourceId,
                Action = AuditAction(context.Request.Method),
                StatusCode = context.Response.StatusCode,
                IpAddress = context.Connection.RemoteIpAddress?.ToString(),
                UserAgent = userAgent[..Math.Min(userAgent.Length, 500)],
                ChangesJson = changesJson
            });
            await db.SaveChangesAsync();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not persist audit event for {Method} {Path}.", context.Request.Method, context.Request.Path);
        }
    }

    private static bool IsMutatingRequest(string method) =>
        method == HttpMethods.Post ||
        method == HttpMethods.Put ||
        method == HttpMethods.Patch ||
        method == HttpMethods.Delete;

    private static string AuditAction(string method) => method switch
    {
        "POST" => "Create",
        "PUT" => "Update",
        "PATCH" => "Update",
        "DELETE" => "Delete",
        _ => "Change"
    };
}
