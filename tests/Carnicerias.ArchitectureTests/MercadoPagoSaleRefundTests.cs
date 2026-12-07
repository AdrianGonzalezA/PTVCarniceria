using System.Net;
using System.Text;
using Carnicerias.Api.Payments;
namespace Carnicerias.ArchitectureTests;
public sealed class MercadoPagoSaleRefundTests
{
    private sealed class Handler(string state="processed") : HttpMessageHandler
    {
        public string Body="";public string? Key;public string? Url;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            Url=request.RequestUri!.ToString();Key=request.Headers.TryGetValues("X-Idempotency-Key",out var keys)?keys.Single():null;
            Body=request.Content is null?"":await request.Content.ReadAsStringAsync(ct);
            return new(HttpStatusCode.Created){Content=new StringContent("{\"id\":\"ORDTEST123\",\"status\":\"refunded\",\"transactions\":{\"refunds\":[{\"id\":\"REFTEST123\",\"transaction_id\":\"PAYTEST123\",\"amount\":\"25.00\",\"status\":\""+state+"\"}]}}",Encoding.UTF8,"application/json")};
        }
    }
    [Fact] public async Task PartialRefundUsesExactPaymentAndPersistedIdempotencyKey()
    {
        var handler=new Handler();var client=new MercadoPagoSaleRefundClient(new HttpClient(handler));var key=Guid.NewGuid();
        var result=await client.RequestAsync("seller-token","ORDTEST123","PAYTEST123",25,100,key,[],CancellationToken.None);
        Assert.True(result.IsCompleted);Assert.Equal(key.ToString("D"),handler.Key);Assert.Contains("PAYTEST123",handler.Body);
        Assert.Contains("25.00",handler.Body);Assert.Equal("https://api.mercadopago.com/v1/orders/ORDTEST123/refund",handler.Url);
        Assert.DoesNotContain("seller-token",handler.Url);
    }
    [Theory]
    [InlineData("processing")]
    [InlineData("created")]
    [InlineData("failed")]
    [InlineData("canceled")]
    public async Task RefundedOrderDoesNotProveItsRefundFinishedProcessing(string state)
    {
        var result=await new MercadoPagoSaleRefundClient(new HttpClient(new Handler(state)))
            .RequestAsync("seller-token","ORDTEST123","PAYTEST123",25,100,Guid.NewGuid(),[],CancellationToken.None);
        Assert.False(result.IsCompleted);Assert.Equal("REFTEST123",result.Id);
    }
}
