using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
namespace Carnicerias.Api.Payments;

public sealed record MercadoPagoSaleRefundResult(string Id,string PaymentId,decimal Amount,string Status)
{public bool IsCompleted=>Status=="processed";}

public sealed class MercadoPagoSaleRefundClient(HttpClient http)
{
    public async Task<MercadoPagoSaleRefundResult> RequestAsync(string token,string orderId,string paymentId,
        decimal amount,decimal originalAmount,Guid idempotencyKey,IReadOnlyCollection<string> knownRefundIds,CancellationToken ct)
    {
        if(idempotencyKey==Guid.Empty||amount<=0||amount>originalAmount||decimal.Round(amount,2)!=amount)throw new ArgumentException("RETURN_REFUND_INVALID");
        using var request=NewRequest(HttpMethod.Post,token,orderId,"/refund");
        request.Headers.Add("X-Idempotency-Key",idempotencyKey.ToString("D"));
        if(amount!=originalAmount)request.Content=JsonContent.Create(new{transactions=new[]{new{id=SafeId(paymentId),amount=amount.ToString("F2",CultureInfo.InvariantCulture)}}});
        using var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);
        response.EnsureSuccessStatusCode();
        return await ReadAsync(response,orderId,paymentId,amount,null,knownRefundIds,ct);
    }
    public async Task<MercadoPagoSaleRefundResult> CheckAsync(string token,string orderId,string paymentId,
        decimal amount,string refundId,CancellationToken ct)
    {
        using var request=NewRequest(HttpMethod.Get,token,orderId,"");
        using var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);response.EnsureSuccessStatusCode();
        return await ReadAsync(response,orderId,paymentId,amount,SafeId(refundId),[],ct);
    }
    private static async Task<MercadoPagoSaleRefundResult> ReadAsync(HttpResponseMessage response,string orderId,string paymentId,
        decimal amount,string? refundId,IReadOnlyCollection<string> excluded,CancellationToken ct)
    {
        await response.Content.LoadIntoBufferAsync(1_000_000,ct);await using var stream=await response.Content.ReadAsStreamAsync(ct);
        using var json=await JsonDocument.ParseAsync(stream,new JsonDocumentOptions{MaxDepth=24},ct);var root=json.RootElement;
        if(root.GetProperty("id").GetString()!=orderId||!root.TryGetProperty("transactions",out var transactions)||!transactions.TryGetProperty("refunds",out var refunds)||refunds.ValueKind!=JsonValueKind.Array)
            throw new InvalidDataException("Refund response did not match the order.");
        var matches=new List<MercadoPagoSaleRefundResult>();
        foreach(var item in refunds.EnumerateArray())
        {
            var id=item.GetProperty("id").GetString()??"";var payment=item.GetProperty("transaction_id").GetString();
            var refunded=item.GetProperty("amount");var text=refunded.ValueKind==JsonValueKind.String?refunded.GetString():refunded.GetRawText();
            if(payment!=paymentId||!decimal.TryParse(text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var value)||value!=amount||
                refundId is not null&&id!=refundId||refundId is null&&excluded.Contains(id))continue;
            var status=item.GetProperty("status").GetString();
            if(status is not ("created" or "processing" or "processed" or "failed" or "canceled"))throw new InvalidDataException("Unknown refund status.");
            matches.Add(new(SafeId(id),payment,value,status));
        }
        if(matches.Count!=1)throw new InvalidDataException("Refund response is missing or ambiguous.");
        return matches[0];
    }
    private static HttpRequestMessage NewRequest(HttpMethod method,string token,string id,string suffix)
    {
        if(string.IsNullOrWhiteSpace(token)||token.Length>4096||token.Any(char.IsWhiteSpace))throw new ArgumentException("RETURN_GATEWAY_NOT_CONFIGURED");
        var request=new HttpRequestMessage(method,"https://api.mercadopago.com/v1/orders/"+SafeId(id)+suffix);
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);return request;
    }
    private static string SafeId(string id)
    {
        if(id.Length is <1 or >100||!id.All(c=>char.IsAsciiLetterOrDigit(c)||c is '_' or '-'))throw new ArgumentException("RETURN_PROVIDER_REFERENCE_INVALID");
        return id;
    }
}
