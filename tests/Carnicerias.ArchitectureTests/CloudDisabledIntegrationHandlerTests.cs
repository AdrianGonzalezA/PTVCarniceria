using Carnicerias.Api.Cloud;

namespace Carnicerias.ArchitectureTests;

public sealed class CloudDisabledIntegrationHandlerTests
{
    [Theory]
    [InlineData("https://wsaa.afip.gov.ar/ws/services/LoginCms")]
    [InlineData("https://api.mercadopago.com/v1/payments")]
    public async Task DisabledIntegrationsNeverReachNetwork(string url)
    {
        using var sink = new NetworkProbe();
        using var guard = new CloudDisabledIntegrationHandler { InnerHandler = sink };
        using var client = new HttpClient(guard);
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(new Uri(url)));
        Assert.Equal(0, sink.Calls);
    }

    private sealed class NetworkProbe : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }
}
