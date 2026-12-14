using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Audit;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Audit;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class AuditChangeCaptureTests
{
    [Fact]
    public async Task SaveChangesCapturesCreatedAndUpdatedValues()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var recorder = new AuditChangeRecorder();
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            context,
            context,
            new EphemeralDataProtectionProvider(),
            recorder);

        var branch = new Branch
        {
            OrganizationId = organizationId,
            Code = "MAIN",
            Name = "Main branch"
        };
        db.Branches.Add(branch);
        await db.SaveChangesAsync();

        branch.Name = "Updated branch";
        await db.SaveChangesAsync();

        var changes = AuditChangeJson.Deserialize(recorder.GetChangesJson());
        Assert.Equal(2, changes.Count);

        var create = Assert.Single(changes, x => x.Operation == "Create");
        Assert.Equal("Branch", create.EntityType);
        Assert.Equal("Main branch", Assert.Single(create.Fields, x => x.Field == "Name").NewValue);

        var update = Assert.Single(changes, x => x.Operation == "Update");
        Assert.Equal("Main branch", Assert.Single(update.Fields, x => x.Field == "Name").OldValue);
        Assert.Equal("Updated branch", Assert.Single(update.Fields, x => x.Field == "Name").NewValue);
    }

    [Fact]
    public async Task SaveChangesMasksSensitiveValues()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var recorder = new AuditChangeRecorder();
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            context,
            context,
            new EphemeralDataProtectionProvider(),
            recorder);

        db.OrganizationInvitations.Add(new OrganizationInvitation
        {
            OrganizationId = organizationId,
            Email = "staff@example.com",
            NormalizedEmail = "STAFF@EXAMPLE.COM",
            DisplayName = "Staff",
            RoleId = Guid.NewGuid(),
            TokenHash = "sensitive-token",
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1)
        });
        await db.SaveChangesAsync();

        var changes = AuditChangeJson.Deserialize(recorder.GetChangesJson());
        var token = Assert.Single(
            Assert.Single(changes).Fields,
            x => x.Field == "TokenHash");
        Assert.Equal("[REDACTED]", token.NewValue);
    }

    [Fact]
    public async Task AuditControllerReturnsParsedChangeDetails()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            context,
            context,
            new EphemeralDataProtectionProvider());
        db.AuditEvents.Add(new AuditEvent
        {
            OrganizationId = organizationId,
            ActorName = "Auditor",
            HttpMethod = "PATCH",
            RouteTemplate = "/api/v1/branches/{id}",
            ResourceType = "branches",
            Action = "Update",
            StatusCode = 200,
            ChangesJson = AuditChangeJson.Serialize([
                new AuditChange(
                    "Branch",
                    Guid.NewGuid().ToString(),
                    "Update",
                    [new AuditFieldChange("Name", true, "Old", true, "New")])
            ])
        });
        await db.SaveChangesAsync();

        var action = await new AuditController(db, context).Get(
            new PaginationQuery { Page = 1, PageSize = 10 },
            null,
            null,
            CancellationToken.None);

        var response = Assert.IsType<PagedResponse<AuditEventResponse>>(
            Assert.IsType<OkObjectResult>(action.Result).Value);
        var change = Assert.Single(Assert.Single(response.Items).Changes);
        Assert.Equal("Update", change.Operation);
        Assert.Equal("New", Assert.Single(change.Fields).NewValue);
    }

    private sealed class TestOrganizationContext(Guid organizationId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId => null;
    }
}
