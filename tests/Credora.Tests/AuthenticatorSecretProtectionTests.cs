using Credora.Application.Abstractions;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class AuthenticatorSecretProtectionTests
{
    [Fact]
    public void IdentityTokenValuesAreProtectedAtRestAndReadableByIdentity()
    {
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseNpgsql("Host=localhost;Database=metadata_only;Username=unused;Password=unused")
            .Options;
        var organizationContext = new TestOrganizationContext();
        using var db = new CredoraDbContext(
            options,
            organizationContext,
            organizationContext,
            new EphemeralDataProtectionProvider());

        var converter = db.Model
            .FindEntityType(typeof(IdentityUserToken<Guid>))!
            .FindProperty(nameof(IdentityUserToken<Guid>.Value))!
            .GetValueConverter();
        Assert.NotNull(converter);

        const string authenticatorSecret = "JBSWY3DPEHPK3PXP";
        var storedValue = converter.ConvertToProvider(authenticatorSecret);

        Assert.NotEqual(authenticatorSecret, storedValue);
        Assert.Equal(authenticatorSecret, converter.ConvertFromProvider(storedValue));
    }

    private sealed class TestOrganizationContext : IOrganizationContext, ICurrentActorContext
    {
        public Guid? OrganizationId => null;
        public bool HasOrganization => false;
        public Guid? UserId => null;
    }
}
