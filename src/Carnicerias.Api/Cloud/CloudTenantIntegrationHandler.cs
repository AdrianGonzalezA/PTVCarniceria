namespace Carnicerias.Api.Cloud;

/// <summary>HttpClientFactory handler scopes are not request scopes; inspect the active request explicitly.</summary>
public sealed class CloudTenantIntegrationHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var context = accessor.HttpContext;
        var binding = context?.RequestServices.GetService<CloudTenantRequestContext>();
        if (binding is not { IsBound: true } || !binding.Tenant.IntegrationsEnabled)
            throw new HttpRequestException("External integrations are unavailable for this tenant request.");
        return base.SendAsync(request, cancellationToken);
    }
}
