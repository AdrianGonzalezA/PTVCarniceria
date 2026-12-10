using System.Security.Cryptography;
using Carnicerias.Api.Cloud;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Carnicerias.ArchitectureTests;

public sealed class CloudTenantProtectionTests
{
    [Fact]
    public void ApplicationDiscriminatorIsolatesEvenTheSameKeyMaterial()
    {
        var folder = Path.Combine(Path.GetTempPath(), "carnicerias-routing-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var a = Settings("TORITO", folder, false);
            var b = Settings("OTRA", folder, false);
            var providers = new CloudTenantProtectionProviders();
            var first = providers.Get(a);
            Assert.Same(first, providers.Get(a));
            var protectedValue = first.CreateProtector("test-purpose").Protect("sensitive-test-value");
            Assert.Equal("sensitive-test-value", first.CreateProtector("test-purpose").Unprotect(protectedValue));
            Assert.Throws<CryptographicException>(() => providers.Get(b).CreateProtector("test-purpose").Unprotect(protectedValue));
        }
        finally
        {
            foreach (var file in Directory.GetFiles(folder)) File.Delete(file);
            Directory.Delete(folder);
        }
    }

    [Fact]
    public async Task OutgoingHandlerUsesCurrentTenantRatherThanCapturedScope()
    {
        var accessor = new HttpContextAccessor();
        using var terminal = new CountingHandler();
        using var handler = new CloudTenantIntegrationHandler(accessor) { InnerHandler = terminal };
        using var client = new HttpClient(handler);
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(new Uri("https://example.invalid")));
        using var allowed = Services(Settings("TORITO", Path.GetTempPath(), true));
        accessor.HttpContext = new DefaultHttpContext { RequestServices = allowed };
        using var response = await client.GetAsync(new Uri("https://example.invalid"));
        Assert.Equal(1, terminal.Calls);
        using var denied = Services(Settings("OTRA", Path.GetTempPath(), false));
        accessor.HttpContext = new DefaultHttpContext { RequestServices = denied };
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(new Uri("https://example.invalid")));
        Assert.Equal(1, terminal.Calls);
        accessor.HttpContext = null;
    }

    private static CloudTenantSettings Settings(string code, string keys, bool integrations) =>
        (CloudTenantResourceTests.Resource(code.ToLowerInvariant(), "test") with
        { DataProtectionKeysPath = keys, IntegrationsEnabled = integrations }).Bind(
            CloudTenantResourceTests.Registration(code), _ => "Host=db;Database=carnicerias_saas_test;Username=carnicerias_saas_app;Password=fake");
    private static ServiceProvider Services(CloudTenantSettings tenant)
    {
        var binding = new CloudTenantRequestContext(); binding.Bind(tenant);
        return new ServiceCollection().AddSingleton(binding).BuildServiceProvider();
    }
    private sealed class CountingHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        { Calls++; return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)); }
    }
}
