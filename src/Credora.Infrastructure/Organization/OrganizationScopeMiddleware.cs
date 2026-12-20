using System.Security.Claims;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Credora.Infrastructure.Organization;

public sealed class OrganizationScopeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, CredoraDbContext db, RequestOrganizationContext organizationContext)
    {
        var userIdValue = context.User.FindFirstValue("sub");
        var hasUserId = Guid.TryParse(userIdValue, out var userId);
        if (context.User.Identity?.IsAuthenticated == true && hasUserId)
        {
            organizationContext.SetActor(userId);
            var now = DateTimeOffset.UtcNow;
            var userIsActive = await db.Users.AsNoTracking()
                .AnyAsync(
                    x => x.Id == userId &&
                         x.IsActive &&
                         x.EmailConfirmed &&
                         (x.LockoutEnd == null || x.LockoutEnd <= now),
                    context.RequestAborted);
            if (!userIsActive)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            if (IsPlatformAdministratorEndpoint(context.Request.Path) &&
                !await db.Users.AsNoTracking().AnyAsync(
                    x => x.Id == userId && x.IsPlatformAdministrator,
                    context.RequestAborted))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }

        if (IsUnscopedEndpoint(context.Request.Path) || context.User.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        if (!Guid.TryParse(context.Request.Headers["X-Organization-Id"], out var organizationId))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { message = "A valid X-Organization-Id is required." });
            return;
        }

        if (!hasUserId)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var assignment = await db.OrganizationUserAssignments
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(x => x.Role)
            .ThenInclude(x => x.Permissions)
            .Include(x => x.RoleAssignments)
            .ThenInclude(x => x.Role)
            .ThenInclude(x => x.Permissions)
            .FirstOrDefaultAsync(
                x => x.UserId == userId &&
                     x.OrganizationId == organizationId &&
                     x.IsActive &&
                     x.Role.OrganizationId == organizationId,
                context.RequestAborted);

        if (assignment is null)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        organizationContext.SetOrganization(organizationId);
        organizationContext.SetAssignedBranch(assignment.BranchId);
        if (context.User.Identity is ClaimsIdentity identity)
        {
            identity.AddClaim(new Claim("organization_id", organizationId.ToString()));
            var permissions = assignment.RoleAssignments
                .SelectMany(roleAssignment => roleAssignment.Role.Permissions)
                .Concat(assignment.Role.Permissions)
                .Select(permission => permission.PermissionCode)
                .Distinct(StringComparer.Ordinal);
            foreach (var permission in permissions)
            {
                identity.AddClaim(new Claim("permission", permission));
            }
        }

        await next(context);
    }

    private static bool IsUnscopedEndpoint(PathString path) =>
        path.StartsWithSegments("/health") ||
        path.StartsWithSegments("/openapi") ||
        path.StartsWithSegments("/api/v1/auth") ||
        path.StartsWithSegments("/api/v1/member") ||
        path.StartsWithSegments("/api/v1/invitations") ||
        path.StartsWithSegments("/api/v1/organizations") ||
        path.StartsWithSegments("/api/v1/admin") ||
        path.StartsWithSegments("/api/v1/payment-callbacks");

    private static bool IsPlatformAdministratorEndpoint(PathString path) =>
        path.StartsWithSegments("/api/v1/organizations") ||
        path.StartsWithSegments("/api/v1/admin");
}
