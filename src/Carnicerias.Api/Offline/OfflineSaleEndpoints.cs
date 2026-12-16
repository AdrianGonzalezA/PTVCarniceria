using Carnicerias.PlatformAccess;
using System.Data;
using System.Security.Cryptography;
using Carnicerias.Api.Cloud;
using Carnicerias.Api.Inventory;
using Carnicerias.Api.Pos;
using Carnicerias.Api.Security;
using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace Carnicerias.Api.Offline;
public static class OfflineSaleEndpoints
{
 public static void MapOfflineSaleEndpoints(this IEndpointRouteBuilder app)
 {
  app.MapPost("/api/offline/prepare",PrepareAsync).RequireOperationalContext();
  app.MapPost("/api/offline/sales",ImportAsync).RequireRateLimiting("offline-upload").WithMetadata(new RequestSizeLimitAttribute(2_500_000));
 }
 private static bool Enabled(IConfiguration config,CloudTenantRequestContext tenant)=>config.GetValue<bool>("OfflineSales:Enabled")&&tenant.IsBound;
 private static bool CanSell(IReadOnlySet<string>? roles)=>roles is not null&&(roles.Contains("cashier")||roles.Contains("administrator"));
 private static IResult Error(int status,string code)=>Results.Json(new{error=new{code,message="No se pudo completar la operación offline",details=Array.Empty<string>()}},statusCode:status);
 public sealed record PrepareRequest(Guid? PriceListId);
 private static async Task<IResult> PrepareAsync(PrepareRequest request,PlatformAccessDbContext db,OperationalContextAccessor access,CloudTenantRequestContext tenant,IConfiguration config,IDataProtectionProvider dp,TimeProvider clock,CancellationToken ct)
 {
  if(!Enabled(config,tenant))return Error(404,"OFFLINE_DISABLED");
  var c=access.Context;if(access.TerminalId is not Guid terminalId||c.CompanyId!=tenant.Tenant.CompanyId||!CanSell(c.Roles))return Error(403,"OFFLINE_FORBIDDEN");
  await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);
  var terminal=await db.PosTerminals.AsNoTracking().SingleAsync(t=>t.Id==terminalId&&t.CompanyId==c.CompanyId,ct);
  var shift=await db.CashierShifts.AsNoTracking().SingleOrDefaultAsync(s=>s.CompanyId==c.CompanyId&&s.BranchId==c.BranchId&&s.CashierId==c.UserId&&s.PosTerminalId==terminalId&&s.Status==CashierShiftStatus.Open,ct);
  if(shift is null||!terminal.IsActive||terminal.CredentialHash is null)return Error(409,"OFFLINE_OPEN_CASH_REQUIRED");
  var list=await (from a in db.BranchPriceLists.AsNoTracking() join p in db.PriceLists.AsNoTracking() on a.PriceListId equals p.Id where a.CompanyId==c.CompanyId&&a.BranchId==c.BranchId&&a.IsActive&&p.CompanyId==c.CompanyId&&p.IsActive&&(request.PriceListId==null||p.Id==request.PriceListId) orderby p.Name,p.Id select p).FirstOrDefaultAsync(ct);
  if(list is null)return Error(409,"OFFLINE_CATALOG_REQUIRED");
  var now=clock.GetUtcNow();
  var prices=await db.ProductPrices.AsNoTracking().Where(p=>p.CompanyId==c.CompanyId&&p.PriceListId==list.Id&&p.EffectiveFromUtc<=now&&(p.EffectiveToUtc==null||p.EffectiveToUtc>now)).ToDictionaryAsync(p=>p.ProductId,ct);
  var taxes=await db.ProductTaxRules.AsNoTracking().Where(t=>t.CompanyId==c.CompanyId&&t.EffectiveFromUtc<=now&&(t.EffectiveToUtc==null||t.EffectiveToUtc>now)).ToDictionaryAsync(t=>t.ProductId,ct);
  var products=await db.CatalogProducts.AsNoTracking().Where(p=>p.CompanyId==c.CompanyId&&p.IsActive&&db.ProductCategories.Any(k=>k.Id==p.CategoryId&&k.CompanyId==c.CompanyId&&k.IsActive)).OrderBy(p=>p.Name).Take(5001).ToArrayAsync(ct);
  if(products.Length>5000)return Error(409,"OFFLINE_CATALOG_TOO_LARGE");
  var alternateCodes=await db.ProductCodes.AsNoTracking().Where(x=>x.CompanyId==c.CompanyId&&x.IsActive&&x.Kind==ProductCodeKind.SaleAlternative).Take(20001).ToArrayAsync(ct);if(alternateCodes.Length>20000)return Error(409,"OFFLINE_CATALOG_TOO_LARGE");var codes=alternateCodes.ToLookup(x=>x.ProductId,x=>x.Code);
  var snapshot=products.Where(p=>prices.ContainsKey(p.Id)&&taxes.ContainsKey(p.Id)&&prices[p.Id].Amount<=1_000_000).Select(p=>new OfflineProduct(p.Id,p.Code,p.Name,p.Unit,(int)p.SaleMode,prices[p.Id].Amount,taxes[p.Id].Id,(int)taxes[p.Id].Treatment,taxes[p.Id].RatePercent,codes[p.Id].ToArray())).ToArray();
  if(snapshot.Length==0)return Error(409,"OFFLINE_CATALOG_REQUIRED");
  var company=await db.Companies.Where(x=>x.Id==c.CompanyId).Select(x=>x.Name).SingleAsync(ct);var branch=await db.Branches.Where(x=>x.Id==c.BranchId&&x.CompanyId==c.CompanyId).Select(x=>x.Name).SingleAsync(ct);var user=await db.Users.Where(x=>x.Id==c.UserId).Select(x=>x.Username).SingleAsync(ct);
  var hours=Math.Clamp(config.GetValue<int?>("OfflineSales:Hours")??8,1,24);var maximum=Math.Clamp(config.GetValue<decimal?>("OfflineSales:MaximumSale")??1_000_000,1,SaleDocumentChoice.FinalConsumerIdentificationThreshold-0.01m);
  var permit=new OfflinePermit(Guid.NewGuid(),c.CompanyId,c.BranchId,terminalId,c.UserId,shift.Id,list.Id,terminal.CredentialHash,company,branch,terminal.Name,user,now,now.AddHours(hours),maximum,snapshot,terminal.ScalePort is null||c.Roles!.Contains("administrator")||c.Permissions.Contains(PlatformPermissionCatalog.PosScaleOverride));
  var assigned=terminal.DeviceAssignments();if(terminal.ScaleDeviceId is Guid scaleId){var scale=await db.BranchDevices.AsNoTracking().SingleOrDefaultAsync(d=>d.Id==scaleId&&d.CompanyId==c.CompanyId&&d.BranchId==c.BranchId&&d.IsActive,ct);if(scale is not null)assigned=assigned with {Scale=scale.ScaleAssignment()};}
  await tx.CommitAsync(ct);return Results.Ok(new{permit=new OfflinePermitCodec(dp).Protect(permit),snapshot=permit with {CredentialHash=""},devices=assigned});
 }
 private static async Task<IResult> ImportAsync(OfflineSyncRequest request,HttpContext http,PlatformAccessDbContext db,PosTerminalAuthenticationService terminals,OperationalContextAccessService contexts,CloudTenantRequestContext tenant,IConfiguration config,IDataProtectionProvider dp,TimeProvider clock,CancellationToken ct)
 {
  if(!Enabled(config,tenant))return Error(404,"OFFLINE_DISABLED");
  if(request is null||request.Sale is null||request.Sale.Lines is null||request.Sale.Lines.Length is <1 or >100||request.Sale.Lines.Any(l=>l is null))return Error(400,"OFFLINE_DATA_INVALID");
  var terminal=await terminals.FindActiveAsync(http.Request.Headers[PosTerminalEndpoints.CredentialHeader].ToString(),ct);
  if(terminal is null)return Error(401,"OFFLINE_TERMINAL_REVOKED");
  OfflinePermit permit;SaleAmountResult amounts;
  try{permit=new OfflinePermitCodec(dp).Unprotect(request.Permit);}
  catch(Exception e)when(e is CryptographicException or ArgumentException or System.Text.Json.JsonException){return Error(400,"OFFLINE_DATA_INVALID");}
  if(permit.CompanyId!=tenant.Tenant.CompanyId||terminal.CompanyId!=permit.CompanyId||terminal.BranchId!=permit.BranchId||terminal.Id!=permit.TerminalId||terminal.CredentialHash!=permit.CredentialHash)return Error(403,"OFFLINE_IDENTITY_MISMATCH");
  var authorized=await contexts.ResolveAsync(permit.CashierId,permit.Id,permit.CompanyId,permit.BranchId,ct);
  if(authorized is null||!CanSell(authorized.Context.Roles))return Error(403,"OFFLINE_CASHIER_REVOKED");
  var input=request.Sale;var hash=OfflineSaleRules.Hash(permit.Id,input);
  try
  {
   await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);await PosTerminalLifecycle.LockAsync(db,terminal.Id,ct);
   var currentTerminal=await terminals.FindActiveAsync(http.Request.Headers[PosTerminalEndpoints.CredentialHeader].ToString(),ct);
   if(currentTerminal?.Id!=permit.TerminalId||currentTerminal.CredentialHash!=permit.CredentialHash)return Error(403,"OFFLINE_TERMINAL_REVOKED");
   var existing=await db.ConfirmedSales.AsNoTracking().SingleOrDefaultAsync(s=>s.CompanyId==permit.CompanyId&&s.SourceDraftId==input.OperationId,ct);
   if(existing is not null)return existing.PaymentRequestHash==hash&&existing.PosTerminalId==permit.TerminalId&&existing.CashierId==permit.CashierId?Results.Ok(Ack(existing,input.OperationId)):Error(409,"OFFLINE_IDEMPOTENCY_CONFLICT");
   amounts=OfflineSaleRules.Calculate(permit,input,clock.GetUtcNow());
   var shift=await db.CashierShifts.SingleOrDefaultAsync(s=>s.Id==permit.ShiftId&&s.CompanyId==permit.CompanyId&&s.BranchId==permit.BranchId&&s.CashierId==permit.CashierId&&s.PosTerminalId==permit.TerminalId,ct);
   if(shift?.Status!=CashierShiftStatus.Open)return Error(409,"OFFLINE_CASH_CLOSED_REVIEW_REQUIRED");
   var choice=SaleDocumentChoice.Create(input.DocumentType,"finalConsumer",null,null,null,amounts.Total);
   var draft=SaleDraft.ImportOffline(input.OperationId,permit.CompanyId,permit.BranchId,permit.CashierId,permit.PriceListId,permit.TerminalId,permit.ShiftId,input.OccurredAtUtc);
   var sale=new ConfirmedSale(permit.CompanyId,permit.BranchId,permit.CashierId,permit.ShiftId,draft.Id,permit.PriceListId,amounts.Total,hash,input.OccurredAtUtc,permit.TerminalId,documentChoice:choice);
   foreach(var line in input.Lines)
   {
    var p=permit.Products.Single(p=>p.Id==line.ProductId);var rule=await db.ProductTaxRules.AsNoTracking().SingleOrDefaultAsync(r=>r.Id==p.TaxRuleId&&r.CompanyId==permit.CompanyId&&r.ProductId==p.Id,ct);
    if(rule is null||rule.RatePercent!=p.TaxRate||(int)rule.Treatment!=p.TaxTreatment)return Error(409,"OFFLINE_TAX_REVIEW_REQUIRED");
    var item=new ConfirmedSaleLine(permit.CompanyId,p.Id,p.Code,p.Name,p.Unit,(ProductSaleMode)p.SaleMode,line.Quantity,p.Price,weightSource:p.SaleMode==1?SaleWeightSource.Unspecified:line.WeightSource=="scale"?SaleWeightSource.SerialScale:SaleWeightSource.ManualWithoutScale);
    var amount=amounts.Lines.Single(a=>a.LineId==p.Id) with {LineId=item.Id};item.SetAmountSnapshot(amount,rule);sale.Lines.Add(item);
   }
   sale.Payments.Add(new(PaymentMethod.Cash,input.Cash,amounts.Total));draft.Confirm(sale.Id,input.OccurredAtUtc);db.SaleDrafts.Add(draft);db.ConfirmedSales.Add(sale);
   foreach(var line in input.Lines.OrderBy(l=>l.ProductId))
   {
    var changed=await StockReconciliationLease.Unlocked(db.BranchInventoryBalances.Where(b=>b.CompanyId==permit.CompanyId&&b.BranchId==permit.BranchId&&b.ProductId==line.ProductId),clock.GetUtcNow()).ExecuteUpdateAsync(s=>s.SetProperty(b=>b.OnHand,b=>b.OnHand-line.Quantity),ct);
    if(changed!=1)return Error(409,"OFFLINE_STOCK_REVIEW_REQUIRED");
    db.InventoryMovements.Add(new(permit.CompanyId,permit.BranchId,line.ProductId,permit.CashierId,input.OperationId,InventoryMovementKind.Sale,-line.Quantity,"Venta registrada sin conexión; conciliación de stock",input.OccurredAtUtc));
   }
   db.CashLedgerMovements.Add(new(permit.CompanyId,permit.BranchId,permit.ShiftId,permit.CashierId,input.OperationId,PaymentMethod.Cash,CashLedgerMovementKind.SalePayment,input.Cash,input.OccurredAtUtc,sale.Id,permit.TerminalId));
   if(input.Cash>amounts.Total)db.CashLedgerMovements.Add(new(permit.CompanyId,permit.BranchId,permit.ShiftId,permit.CashierId,Guid.NewGuid(),PaymentMethod.Cash,CashLedgerMovementKind.Change,amounts.Total-input.Cash,input.OccurredAtUtc,sale.Id,permit.TerminalId));
   await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return Results.Ok(Ack(sale,input.OperationId));
  }
  catch(ArgumentException){return Error(400,"OFFLINE_DATA_INVALID");}
  catch(Exception e)when(e is DbUpdateException or PostgresException){return Error(409,"OFFLINE_RETRY");}
 }
 private static object Ack(ConfirmedSale sale,Guid operationId)=>new{operationId,saleId=sale.Id,total=sale.Total,documentType=sale.DocumentType.ToString(),fiscalPending=sale.DocumentType!=SaleDocumentType.NonFiscalTicket};
}
