using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Api.Documents;
using Credora.Application.Abstractions;
using Credora.Domain.Customers;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Credora.Tests;

public sealed class CustomerDuplicateDetectionTests
{
    [Fact]
    public async Task CreateRejectsNationalIdAlreadyPresentInActiveOrganization()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = CreateOptions();
        await using var db = CreateDbContext(options, context);
        db.Customers.Add(CreateCustomer(organizationId, "NID-123"));
        await db.SaveChangesAsync();

        var action = await CreateController(db, context).Create(
            CreateRequest(" NID-123 "),
            CancellationToken.None);

        var conflict = Assert.IsType<ConflictObjectResult>(action.Result);
        Assert.Equal(
            "A customer with this national ID already exists in the active organization.",
            conflict.Value);
    }

    [Fact]
    public async Task CreateAllowsNationalIdUsedOnlyByAnotherOrganization()
    {
        var organizationId = Guid.NewGuid();
        var otherOrganizationId = Guid.NewGuid();
        var options = CreateOptions();
        var otherContext = new TestOrganizationContext(otherOrganizationId);
        await using (var otherDb = CreateDbContext(options, otherContext))
        {
            otherDb.Customers.Add(CreateCustomer(otherOrganizationId, "NID-123"));
            await otherDb.SaveChangesAsync();
        }

        var context = new TestOrganizationContext(organizationId);
        await using var db = CreateDbContext(options, context);
        var action = await CreateController(db, context).Create(
            CreateRequest("NID-123"),
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(action.Result);
        var created = Assert.Single(await db.Customers.ToListAsync());
        Assert.Equal(organizationId, created.OrganizationId);
    }

    [Fact]
    public void NationalIdUniqueIndexIsOrganizationScoped()
    {
        var context = new TestOrganizationContext(Guid.NewGuid());
        using var db = CreateDbContext(CreateOptions(), context);

        var index = Assert.Single(
            db.Model.FindEntityType(typeof(Customer))!.GetIndexes(),
            candidate => candidate.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(Customer.OrganizationId), nameof(Customer.NationalId)]));

        Assert.True(index.IsUnique);
    }

    private static DbContextOptions<CredoraDbContext> CreateOptions() =>
        new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

    private static CredoraDbContext CreateDbContext(
        DbContextOptions<CredoraDbContext> options,
        TestOrganizationContext context) =>
        new(options, context, context, new EphemeralDataProtectionProvider());

    private static CustomersController CreateController(
        CredoraDbContext db,
        TestOrganizationContext context) =>
        new(
            db,
            context,
            context,
            new UnusedMalwareScanner(),
            new UnusedCustomerDocumentStorage(),
            NullLogger<CustomersController>.Instance);

    private static Customer CreateCustomer(Guid organizationId, string nationalId) =>
        new()
        {
            OrganizationId = organizationId,
            CustomerType = CustomerType.Individual,
            FirstName = "Test",
            LastName = "Customer",
            NationalId = nationalId
        };

    private static CreateCustomerRequest CreateRequest(string nationalId) =>
        new(
            CustomerType.Individual,
            null,
            "New",
            "Customer",
            null,
            nationalId,
            null,
            null,
            null,
            null);

    private sealed class TestOrganizationContext(Guid organizationId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId => null;
    }

    private sealed class UnusedMalwareScanner : IDocumentMalwareScanner
    {
        public Task<MalwareScanResult> ScanAsync(Stream content, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class UnusedCustomerDocumentStorage : ICustomerDocumentStorage
    {
        public Task StoreAsync(
            Guid organizationId,
            Guid customerId,
            Guid documentId,
            Stream content,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Stream> OpenReadAsync(
            Guid organizationId,
            Guid customerId,
            Guid documentId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task DeleteAsync(
            Guid organizationId,
            Guid customerId,
            Guid documentId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
