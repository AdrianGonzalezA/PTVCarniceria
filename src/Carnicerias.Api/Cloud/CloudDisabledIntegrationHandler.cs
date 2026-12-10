namespace Carnicerias.Api.Cloud;

/// <summary>Registered on every factory HTTP client when the cloud operator disables integrations.</summary>
public sealed class CloudDisabledIntegrationHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => throw new HttpRequestException("External integrations are disabled in this cloud installation.");
}
