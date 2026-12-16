using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Carnicerias.Domain.Sales;
using Microsoft.AspNetCore.DataProtection;
namespace Carnicerias.Api.Offline;
public sealed record OfflineProduct(Guid Id,string Code,string Name,string Unit,int SaleMode,decimal Price,Guid TaxRuleId,int TaxTreatment,decimal TaxRate,string[]? Codes=null);
public sealed record OfflinePermit(Guid Id,Guid CompanyId,Guid BranchId,Guid TerminalId,Guid CashierId,Guid ShiftId,Guid PriceListId,string CredentialHash,string CompanyName,string BranchName,string TerminalName,string CashierName,DateTimeOffset IssuedAtUtc,DateTimeOffset ExpiresAtUtc,decimal MaximumSale,OfflineProduct[] Products,bool ManualWeightsAllowed=true);
public sealed record OfflineSaleLine(Guid ProductId,decimal Quantity,string WeightSource="manual");
public sealed record OfflineSaleInput(Guid OperationId,DateTimeOffset OccurredAtUtc,decimal Cash,string DocumentType,OfflineSaleLine[] Lines);
public sealed record OfflineSyncRequest(string Permit,OfflineSaleInput Sale) { public override string ToString()=>nameof(OfflineSyncRequest); }
public sealed class OfflinePermitCodec(IDataProtectionProvider protection)
{
 private readonly IDataProtector protector=protection.CreateProtector("Carnicerias.OfflineSales.v1");
 public string Protect(OfflinePermit permit)=>protector.Protect(JsonSerializer.Serialize(permit));
 public OfflinePermit Unprotect(string token)
 {
  if(string.IsNullOrEmpty(token)||token.Length>2_000_000)throw new ArgumentException("Invalid offline permit.");
  return JsonSerializer.Deserialize<OfflinePermit>(protector.Unprotect(token))??throw new ArgumentException("Invalid offline permit.");
 }
}
public static class OfflineSaleRules
{
 public static SaleAmountResult Calculate(OfflinePermit permit,OfflineSaleInput input,DateTimeOffset receivedAt)
 {
  if(input.OperationId==Guid.Empty||input.Lines is null||input.Lines.Length is <1 or >100||input.Lines.Any(l=>l is null)||input.Lines.Select(l=>l.ProductId).Distinct().Count()!=input.Lines.Length||input.OccurredAtUtc<permit.IssuedAtUtc||input.OccurredAtUtc>permit.ExpiresAtUtc||input.OccurredAtUtc>receivedAt.AddMinutes(5)||receivedAt>permit.ExpiresAtUtc.AddDays(7)||input.DocumentType is not("nonFiscalTicket" or "electronicInvoice")||input.Cash<=0||decimal.Round(input.Cash,2)!=input.Cash||input.Cash>20_000_000)throw new ArgumentException("Invalid offline operation.");
  var products=permit.Products.ToDictionary(p=>p.Id);var amounts=new List<SaleAmountInput>();
  foreach(var line in input.Lines)
  {
   if(!products.TryGetValue(line.ProductId,out var product)||line.Quantity is <=0 or >10000||decimal.Round(line.Quantity,3)!=line.Quantity||product.SaleMode==1&&decimal.Truncate(line.Quantity)!=line.Quantity||line.WeightSource is not("manual" or "scale")||product.SaleMode==0&&!permit.ManualWeightsAllowed&&line.WeightSource!="scale")throw new ArgumentException("Invalid offline product or quantity.");
   amounts.Add(new(line.ProductId,line.Quantity,product.Price,0,(SaleTaxTreatment)product.TaxTreatment,product.TaxRate));
  }
  var result=SaleAmountCalculator.Calculate(amounts,0);
  if(result.Total>permit.MaximumSale||input.Cash<result.Total)throw new ArgumentException("Offline cash or limit invalid.");
  return result;
 }
 public static string Hash(Guid permitId,OfflineSaleInput input)
 {
  var canonical=new {Permit=permitId.ToString("N"),Operation=input.OperationId.ToString("N"),At=input.OccurredAtUtc.ToUniversalTime().ToString("O",System.Globalization.CultureInfo.InvariantCulture),Cash=input.Cash.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture),input.DocumentType,Lines=input.Lines.OrderBy(l=>l.ProductId).Select(l=>new{Product=l.ProductId.ToString("N"),Quantity=l.Quantity.ToString("0.000",System.Globalization.CultureInfo.InvariantCulture),l.WeightSource}).ToArray()};
  return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(canonical))));
 }
 public static string Hash(OfflineSaleInput input)=>Hash(Guid.Empty,input);
}
