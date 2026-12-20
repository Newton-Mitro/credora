using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Customers;
using Credora.Domain.Memberships;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;

namespace Credora.Tests;

public sealed class MembersControllerTests
{
    [Fact]
    public async Task GetCertificate_AllowsActiveMemberInPendingVerificationOrganization()
    {
        var organizationId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            organizationContext,
            organizationContext,
            new EphemeralDataProtectionProvider());
        var organization = new Organization
        {
            Id = organizationId,
            Code = "PENDING",
            Name = "Pending Organization"
        };
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerType = CustomerType.Individual,
            FirstName = "Member",
            LastName = "Name"
        };
        var member = new Member
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerId = customer.Id,
            MemberNumber = "MB-001",
            Status = MemberStatus.Active
        };
        db.AddRange(organization, customer, member);
        await db.SaveChangesAsync();

        var controller = new MembersController(db, organizationContext, null!);
        var result = await controller.GetCertificate(member.Id, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<Credora.Api.Contracts.MemberCertificateResponse>(okResult.Value);
        Assert.Equal("Pending Organization", response.OrganizationName);
        Assert.Equal("Member Name", response.MemberName);
        Assert.Equal("MB-001", response.MemberNumber);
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
