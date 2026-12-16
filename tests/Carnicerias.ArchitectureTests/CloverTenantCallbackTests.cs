using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Carnicerias.Api.Cloud;
using Carnicerias.Api.Payments;

namespace Carnicerias.ArchitectureTests;

public sealed class CloverTenantCallbackTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnboundCloudNeverFallsBackToLegacyCallback(bool cloudEnabled)
    {
        using var services = new ServiceCollection().AddScoped<CloudTenantRequestContext>()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string,string?> { ["CloudTenant:Enabled"] = cloudEnabled.ToString() }).Build())
            .BuildServiceProvider();
        using var scope = services.CreateScope();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        Assert.Equal(cloudEnabled ? null : CloverOAuthFlow.CallbackUrl, CloverTenantCallback.ForRequest(http));
    }

    [Fact]
    public void CallbackIsCanonicalAndCompanySpecific()
    {
        const string origin = "https://clover-lab.example.com/";
        Assert.Equal("https://clover-lab.example.com/tenants/TORITO/clover/callback", CloverTenantCallback.Address(origin, "TORITO"));
        Assert.NotEqual(CloverTenantCallback.Address(origin, "TORITO"), CloverTenantCallback.Address(origin, "PILOTO"));
        Assert.False(CloverTenantCallback.AllowsSaasRequest(false, origin));
        Assert.True(CloverTenantCallback.AllowsSaasRequest(true, origin));
        Assert.False(CloverTenantCallback.AllowsSaasRequest(true, null));
    }

    [Theory]
    [InlineData("http://example.com")]
    [InlineData("https://10.10.0.7")]
    [InlineData("https://localhost")]
    [InlineData("https://example.com/path")]
    [InlineData("https://example.com?tenant=PILOTO")]
    [InlineData("https://example.com#fragment")]
    [InlineData("https://user:password@example.com")]
    [InlineData("https://example.com:18444")]
    [InlineData(" https://example.com")]
    public void InvalidOrNonPublicOriginKeepsSaasClosed(string origin)
    {
        Assert.Null(CloverTenantCallback.Address(origin, "TORITO"));
        Assert.False(CloverTenantCallback.AllowsSaasRequest(true, origin));
    }

    [Theory]
    [InlineData("torito")]
    [InlineData("TORITO/../PILOTO")]
    [InlineData("TORITO%2Fclover")]
    [InlineData("")]
    public void InvalidCodeCannotSelectCallback(string code)
        => Assert.Null(CloverTenantCallback.Address("https://clover-lab.example.com", code));

    [Fact]
    public void OAuthUsesExactTenantCallbackAndPreservesLegacyDefault()
    {
        var target = CloverTenantCallback.Address("https://clover-lab.example.com", "TORITO")!;
        var url = CloverOAuthFlow.AuthorizeUrl("APP", "state", target);
        Assert.Contains("redirect_uri=" + Uri.EscapeDataString(target), url);
        Assert.DoesNotContain(Uri.EscapeDataString(CloverOAuthFlow.CallbackUrl), url);
        Assert.Contains(Uri.EscapeDataString(CloverOAuthFlow.CallbackUrl), CloverOAuthFlow.AuthorizeUrl("APP", "state"));
    }
}
