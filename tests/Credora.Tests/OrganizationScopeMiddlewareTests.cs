using System.Security.Claims;
using Credora.Api.Authorization;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class OrganizationScopeMiddlewareTests
{
    [Fact]
    public async Task ActiveAssignmentSetsOrganizationAndCombinesPermissionsAcrossRoles()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var httpContext = CreateAuthenticatedRequest(fixture.UserId, fixture.OrganizationId);
        var nextCalled = false;
        var middleware = new OrganizationScopeMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(httpContext, db, fixture.Context);

        Assert.True(nextCalled);
        Assert.Equal(fixture.UserId, fixture.Context.UserId);
        Assert.Equal(fixture.OrganizationId, fixture.Context.OrganizationId);
        Assert.Contains(
            httpContext.User.FindAll("permission"),
            claim => claim.Value == PermissionCodes.BranchRead);
        Assert.Contains(
            httpContext.User.FindAll("permission"),
            claim => claim.Value == "customers.read");
        Assert.Equal(
            fixture.OrganizationId.ToString(),
            httpContext.User.FindFirstValue("organization_id"));
    }

    [Fact]
    public async Task AssignmentToAnotherOrganizationIsForbidden()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var requestedOrganizationId = Guid.NewGuid();
        var httpContext = CreateAuthenticatedRequest(fixture.UserId, requestedOrganizationId);
        var nextCalled = false;
        var middleware = new OrganizationScopeMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(httpContext, db, fixture.Context);

        Assert.Equal(StatusCodes.Status403Forbidden, httpContext.Response.StatusCode);
        Assert.False(nextCalled);
        Assert.Null(fixture.Context.OrganizationId);
        Assert.Null(httpContext.User.FindFirst("organization_id"));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task InactiveOrUnverifiedUserIsUnauthorized(bool isActive, bool emailConfirmed)
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var user = await db.Users.SingleAsync();
        user.IsActive = isActive;
        user.EmailConfirmed = emailConfirmed;
        await db.SaveChangesAsync();

        var httpContext = CreateAuthenticatedRequest(fixture.UserId, fixture.OrganizationId);
        var nextCalled = false;
        var middleware = new OrganizationScopeMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(httpContext, db, fixture.Context);

        Assert.Equal(StatusCodes.Status401Unauthorized, httpContext.Response.StatusCode);
        Assert.False(nextCalled);
        Assert.Null(fixture.Context.OrganizationId);
        Assert.Null(httpContext.User.FindFirst("organization_id"));
    }

    [Fact]
    public async Task MissingOrganizationHeaderIsRejected()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var httpContext = new DefaultHttpContext();
        httpContext.User = CreateAuthenticatedPrincipal(fixture.UserId);
        var nextCalled = false;
        var middleware = new OrganizationScopeMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(httpContext, db, fixture.Context);

        Assert.Equal(StatusCodes.Status400BadRequest, httpContext.Response.StatusCode);
        Assert.False(nextCalled);
        Assert.Null(fixture.Context.OrganizationId);
    }

    private static async Task<OrganizationScopeFixture> CreateFixtureAsync()
    {
        var organizationId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var context = new RequestOrganizationContext();
        var seedContext = new RequestOrganizationContext();
        seedContext.SetOrganization(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = CreateDbContext(options, seedContext);
        var role = new OrganizationRole
        {
            OrganizationId = organizationId,
            Code = "TELLER",
            Name = "Teller",
            Permissions =
            [
                new OrganizationRolePermission
                {
                    OrganizationId = organizationId,
                    PermissionCode = PermissionCodes.BranchRead
                }
            ]
        };
        var additionalRole = new OrganizationRole
        {
            OrganizationId = organizationId,
            Code = "AUDITOR",
            Name = "Auditor",
            Permissions =
            [
                new OrganizationRolePermission
                {
                    OrganizationId = organizationId,
                    PermissionCode = "customers.read"
                }
            ]
        };
        var user = new CredoraUser
        {
            Id = userId,
            UserName = "teller@example.test",
            NormalizedUserName = "TELLER@EXAMPLE.TEST",
            Email = "teller@example.test",
            NormalizedEmail = "TELLER@EXAMPLE.TEST",
            DisplayName = "Test Teller",
            IsActive = true,
            EmailConfirmed = true
        };

        db.Organizations.Add(new Organization
        {
            Id = organizationId,
            Code = "TEST",
            Name = "Test Organization"
        });
        db.Users.Add(user);
        db.OrganizationRoles.AddRange(role, additionalRole);
        var assignment = new OrganizationUserAssignment
        {
            OrganizationId = organizationId,
            RoleId = role.Id,
            UserId = userId,
            IsActive = true,
            User = user,
            Role = role,
            RoleAssignments =
            [
                new OrganizationUserAssignmentRole
                {
                    OrganizationId = organizationId,
                    RoleId = role.Id,
                    UserId = userId,
                    Role = role
                },
                new OrganizationUserAssignmentRole
                {
                    OrganizationId = organizationId,
                    RoleId = additionalRole.Id,
                    UserId = userId,
                    Role = additionalRole
                }
            ]
        };
        db.OrganizationUserAssignments.Add(assignment);
        await db.SaveChangesAsync();

        return new OrganizationScopeFixture(options, context, organizationId, userId);
    }

    private static CredoraDbContext CreateDbContext(
        DbContextOptions<CredoraDbContext> options,
        RequestOrganizationContext context) =>
        new(options, context, context, new EphemeralDataProtectionProvider());

    private static DefaultHttpContext CreateAuthenticatedRequest(Guid userId, Guid organizationId)
    {
        var context = new DefaultHttpContext();
        context.User = CreateAuthenticatedPrincipal(userId);
        context.Request.Headers["X-Organization-Id"] = organizationId.ToString();
        return context;
    }

    private static ClaimsPrincipal CreateAuthenticatedPrincipal(Guid userId) =>
        new(new ClaimsIdentity(
            [new Claim("sub", userId.ToString())],
            authenticationType: "test"));

    private sealed record OrganizationScopeFixture(
        DbContextOptions<CredoraDbContext> Options,
        RequestOrganizationContext Context,
        Guid OrganizationId,
        Guid UserId);
}
