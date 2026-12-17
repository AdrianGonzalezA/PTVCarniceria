using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Carnicerias.Infrastructure;
namespace Carnicerias.Api.Payments;
public sealed record CloverBridgeResult(string Status,string ExternalId,string MerchantId,string DeviceId,
    string? Reason=null,string? PaymentId=null,long? AmountCents=null,string? Currency=null,bool Retrieved=false,
    bool Closed=false,bool Offline=true,string? Result=null,JsonElement? Challenge=null);
public sealed class CloverBridgeClient(HttpClient http,IConfiguration configuration)
{
    public bool QrEnabled=>configuration.GetValue<bool>("Clover:QrEnabled");
    public bool Enabled=>configuration.GetValue<bool>("Clover:PaymentsEnabled");
    public async Task<CloverBridgeResult> ExecuteAsync(CloverPaymentIntent intent,Guid tenantId,string action,string token,
        Guid? challengeId,bool? accept,CancellationToken ct)
    {
        if(!Enabled)throw new HttpRequestException("Clover payments unavailable.");
        var key=File.ReadAllText("/run/secrets/aspnet/Clover__BridgeKey").Trim();
        if(key.Length!=64||!key.All(Uri.IsHexDigit))throw new HttpRequestException("Clover service unavailable.");
        using var request=new HttpRequestMessage(HttpMethod.Post,"http://clover-bridge:8080/command");
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        request.Content=JsonContent.Create(new{action,tenantId,companyId=intent.CompanyId,registerId=intent.PosTerminalId,
            intent.ClientId,intent.MerchantId,intent.DeviceId,raid=intent.RemoteApplicationId,intent.ExternalId,intent.ExternalReferenceId,
            intent.AmountCents,intent.PaymentMode,sentAtUtc=intent.CreatedAtUtc,accessToken=token,challengeId,accept});
        using var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);
        response.EnsureSuccessStatusCode();await response.Content.LoadIntoBufferAsync(160000,ct);
        var result=await response.Content.ReadFromJsonAsync<CloverBridgeResult>(ct)??throw new HttpRequestException("Empty Clover response.");
        if(result.ExternalId!=intent.ExternalId||result.MerchantId!=intent.MerchantId||result.DeviceId!=intent.DeviceId)
            throw new HttpRequestException("Clover response mismatch.");
        return result;
    }
}
