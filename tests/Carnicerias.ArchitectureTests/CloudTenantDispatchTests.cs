using System.Collections.Concurrent;
using Carnicerias.Api.Cloud;
using Carnicerias.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Carnicerias.ArchitectureTests;

public sealed class CloudTenantDispatchTests
{
    [Fact]
    public async Task ConcurrentRequestsKeepIndependentDatabaseBindings()
    {
        var a = Tenant("TORITO", "carnicerias_saas_a");
        var b = Tenant("OTRA", "carnicerias_saas_b");
        var resolver = new Resolver(a, b);
        using var services = Services(resolver);
        var pipeline = Pipeline(services, a, async context =>
        {
            var binding = context.RequestServices.GetRequiredService<CloudTenantRequestContext>();
            var expected = context.Request.Headers["Expected-Code"].ToString();
            Assert.Equal(expected, binding.Tenant.Code);
            var db = context.RequestServices.GetRequiredService<PlatformAccessDbContext>();
            var connection = db.Database.GetDbConnection();
            Assert.Equal(expected == "TORITO" ? "carnicerias_saas_a" : "carnicerias_saas_b", connection.Database);
            await Task.Yield();
            Assert.Equal(expected, binding.Tenant.Code);
            Assert.Equal("/api/sessions", context.Request.Path);
        });
        await Task.WhenAll(Enumerable.Range(0, 40).Select(async i =>
        {
            await using var scope = services.CreateAsyncScope();
            var code = i % 2 == 0 ? "TORITO" : "OTRA";
            var context = Context(scope.ServiceProvider, "/tenants/" + code + "/api/sessions");
            context.Request.Headers["Expected-Code"] = code;
            context.Request.Headers["X-Tenant-Id"] = code == "TORITO" ? b.TenantId.ToString() : a.TenantId.ToString();
            await pipeline(context);
            Assert.Equal(200, context.Response.StatusCode);
            Assert.Equal("/tenants/" + code + "/api/sessions", context.Request.Path);
        }));
    }

    [Theory]
    [InlineData("/tenants/DESCONOCIDA/api/sessions", 404)]
    [InlineData("/tenants/DOWN/api/sessions", 503)]
    [InlineData("/tenants/torito/api/sessions", 404)]
    public async Task InvalidDestinationNeverResolvesBusinessServicesOrUsesDefault(string path, int status)
    {
        var a = Tenant("TORITO", "carnicerias_saas_a");
        var resolver = new Resolver(a);
        using var services = Services(resolver);
        var reached = false;
        var pipeline = Pipeline(services, a, _ => { reached = true; return Task.CompletedTask; });
        await using var scope = services.CreateAsyncScope();
        var context = Context(scope.ServiceProvider, path);
        await pipeline(context);
        Assert.Equal(status, context.Response.StatusCode);
        Assert.False(reached);
        Assert.False(scope.ServiceProvider.GetRequiredService<CloudTenantRequestContext>().IsBound);
        Assert.DoesNotContain("TORITO", resolver.Calls);
    }

    [Fact]
    public async Task LegacyAliasSelectsOnlyConfiguredDefault()
    {
        var a = Tenant("TORITO", "carnicerias_saas_a");
        var b = Tenant("OTRA", "carnicerias_saas_b");
        using var services = Services(new Resolver(a, b));
        var pipeline = Pipeline(services, a, context =>
        {
            Assert.Equal(a.TenantId, context.RequestServices.GetRequiredService<CloudTenantRequestContext>().Tenant.TenantId);
            Assert.Equal(PathString.Empty, context.Request.PathBase);
            return Task.CompletedTask;
        });
        await using var scope = services.CreateAsyncScope();
        var context = Context(scope.ServiceProvider, "/api/sessions");
        context.Request.Headers["X-Tenant-Code"] = "OTRA";
        await pipeline(context);
        Assert.Equal(200, context.Response.StatusCode);
    }

    private static CloudTenantSettings Tenant(string code, string database) =>
        CloudTenantResourceTests.Resource(code.ToLowerInvariant(), database).Bind(CloudTenantResourceTests.Registration(code),
            _ => "Host=db;Database=" + database + ";Username=carnicerias_saas_app;Password=fake");
    private static ServiceProvider Services(Resolver resolver)
    {
        var services = new ServiceCollection().AddScoped<CloudTenantRequestContext>()
            .AddSingleton<ICloudTenantResolver>(resolver);
        services.AddDbContext<PlatformAccessDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<CloudTenantRequestContext>().Tenant.ConnectionString));
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }
    private static RequestDelegate Pipeline(IServiceProvider services, CloudTenantSettings defaultTenant, RequestDelegate endpoint)
    {
        var app = new ApplicationBuilder(services);
        app.UseCloudTenantRouting(defaultTenant);
        app.Run(endpoint);
        return app.Build();
    }
    private static DefaultHttpContext Context(IServiceProvider services, string path) => new()
    { RequestServices = services, Request = { Path = path }, Response = { Body = new MemoryStream() } };
    private sealed class Resolver(params CloudTenantSettings[] tenants) : ICloudTenantResolver
    {
        public ConcurrentBag<string> Calls { get; } = [];
        public Task<CloudTenantSettings?> ResolveAsync(string code, CancellationToken cancellationToken)
        {
            Calls.Add(code);
            if (code == "DOWN") throw new InvalidOperationException("Unavailable resource");
            return Task.FromResult(tenants.SingleOrDefault(t => t.Code == code));
        }
    }
}
