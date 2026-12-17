using System.Data;
using System.Text.Json;
using Carnicerias.Api.Cloud;
using Carnicerias.Api.Security;
using Carnicerias.Api.Sales;
using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace Carnicerias.Api.Payments;
public static class CloverPaymentEndpoints
{
    public static IEndpointRouteBuilder MapCloverPaymentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group=endpoints.MapGroup("/api/sales/drafts/{draftId:guid}/checkout/{checkoutId:guid}/instruments/{instrumentId:guid}/clover");
        group.MapGet("",GetAsync).RequireOperationalContext();
        group.MapPost("",(Guid draftId,Guid checkoutId,Guid instrumentId,PlatformAccessDbContext db,OperationalContextAccessor owner,
            CloverAccessTokenResolver tokens,CloverBridgeClient bridge,CloudTenantRequestContext cloud,TimeProvider clock,HttpContext http,CancellationToken ct)=>
            RunAsync(draftId,checkoutId,instrumentId,"start",null,db,owner,tokens,bridge,cloud,clock,http,ct)).RequireOperationalContext();
        group.MapPost("/qr",(Guid draftId,Guid checkoutId,Guid instrumentId,PlatformAccessDbContext db,OperationalContextAccessor owner,
            CloverAccessTokenResolver tokens,CloverBridgeClient bridge,CloudTenantRequestContext cloud,TimeProvider clock,HttpContext http,CancellationToken ct)=>
            RunAsync(draftId,checkoutId,instrumentId,"start-qr",null,db,owner,tokens,bridge,cloud,clock,http,ct)).RequireOperationalContext();
        foreach(var action in new[]{"check","cancel"})
        {
            var operation=action;
            group.MapPost("/"+operation,(Guid draftId,Guid checkoutId,Guid instrumentId,PlatformAccessDbContext db,OperationalContextAccessor owner,
                CloverAccessTokenResolver tokens,CloverBridgeClient bridge,CloudTenantRequestContext cloud,TimeProvider clock,HttpContext http,CancellationToken ct)=>
                RunAsync(draftId,checkoutId,instrumentId,operation,null,db,owner,tokens,bridge,cloud,clock,http,ct)).RequireOperationalContext();
        }
        group.MapPost("/decision",(Guid draftId,Guid checkoutId,Guid instrumentId,DecisionRequest? request,PlatformAccessDbContext db,
            OperationalContextAccessor owner,CloverAccessTokenResolver tokens,CloverBridgeClient bridge,CloudTenantRequestContext cloud,
            TimeProvider clock,HttpContext http,CancellationToken ct)=>RunAsync(draftId,checkoutId,instrumentId,"decision",request,db,owner,tokens,bridge,cloud,clock,http,ct)).RequireOperationalContext();
        return endpoints;
    }
    private static IQueryable<CloverPaymentIntent> Owned(PlatformAccessDbContext db,OperationalContextAccessor owner,
        Guid draft,Guid checkout,Guid instrument)=>db.CloverPaymentIntents.Where(x=>x.CompanyId==owner.Context.CompanyId&&
            x.BranchId==owner.Context.BranchId&&x.CashierId==owner.Context.UserId&&x.PosTerminalId==owner.TerminalId&&
            x.SaleDraftId==draft&&x.SaleCheckoutId==checkout&&x.CheckoutInstrumentId==instrument);
    private static async Task<IResult> GetAsync(Guid draftId,Guid checkoutId,Guid instrumentId,PlatformAccessDbContext db,
        OperationalContextAccessor owner,HttpContext http,CancellationToken ct)
    {
        http.Response.Headers.CacheControl="no-store";var intent=await Owned(db,owner,draftId,checkoutId,instrumentId).AsNoTracking().SingleOrDefaultAsync(ct);
        return intent is null?Results.NoContent():Results.Ok(View(intent,null));
    }
    internal static async Task<IResult> RunAsync(Guid draftId,Guid checkoutId,Guid instrumentId,string action,DecisionRequest? decision,
        PlatformAccessDbContext db,OperationalContextAccessor owner,CloverAccessTokenResolver tokens,CloverBridgeClient bridge,
        CloudTenantRequestContext cloud,TimeProvider clock,HttpContext http,CancellationToken ct)
    {
        http.Response.Headers.CacheControl="no-store";
        if(!string.IsNullOrEmpty(http.Request.Headers.Origin)&&!RequestOriginValidator.IsAllowed(http.Request.Headers.Origin.ToString(),http.Request))return Error(403,"CSRF_REJECTED");
        if(!cloud.IsBound||!cloud.Tenant.IntegrationsEnabled||!bridge.Enabled)return Error(409,"CLOVER_UNAVAILABLE");
        if(action=="start-qr"&&!bridge.QrEnabled)return Error(409,"CLOVER_QR_NOT_ENABLED");
        if(owner.TerminalId is null||action=="decision"&&(decision is null||decision.ChallengeId==Guid.Empty))return Error(400,"VALIDATION_ERROR");
        // Verify ownership before any token refresh or provider call.
        if(!await db.SaleCheckouts.AnyAsync(x=>x.Id==checkoutId&&x.SaleDraftId==draftId&&x.CompanyId==owner.Context.CompanyId&&
            x.BranchId==owner.Context.BranchId&&x.CashierId==owner.Context.UserId&&x.PosTerminalId==owner.TerminalId,ct))return Error(404,"CHECKOUT_NOT_FOUND");
        var access=await tokens.ResolveAsync(owner.Context.CompanyId,owner.Context.UserId,ct);
        if(access.ErrorCode is {} accessError)return Error(409,accessError);
        CloverPaymentIntent intent;var send=false;
        try
        {
            await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
            if(!await SaleDraftTransactionLock.AcquireAsync(db,owner.Context.CompanyId,owner.Context.BranchId,draftId,ct))return Error(404,"DRAFT_NOT_FOUND");
            var checkout=await db.SaleCheckouts.Include(x=>x.Instruments).SingleAsync(x=>x.Id==checkoutId,ct);
            var instrument=checkout.Instruments.SingleOrDefault(x=>x.Id==instrumentId&&x.Method==PaymentMethod.Clover);
            if(instrument is null)return Error(404,"PAYMENT_OPERATION_NOT_FOUND");
            var shift=await db.CashierShifts.SingleOrDefaultAsync(x=>x.Id==checkout.CashierShiftId&&x.CompanyId==owner.Context.CompanyId&&
                x.BranchId==owner.Context.BranchId&&x.PosTerminalId==owner.TerminalId&&x.CashierId==owner.Context.UserId&&x.Status==CashierShiftStatus.Open,ct);
            if(shift is null)return Error(409,"CASHIER_SHIFT_REQUIRED");
            var existing=await Owned(db,owner,draftId,checkoutId,instrumentId).SingleOrDefaultAsync(ct);
            if(existing is null)
            {
                if(action is not ("start" or "start-qr")||checkout.Status is not(SaleCheckoutStatus.Committed or SaleCheckoutStatus.PendingBalance)||
                    instrument.Status!=SaleCheckoutInstrumentStatus.Prepared)return Error(409,"PAYMENT_NOT_STARTABLE");
                if(checkout.Instruments.Any(x=>x.Method==PaymentMethod.MercadoPago&&x.Status!=SaleCheckoutInstrumentStatus.Rejected)||
                    await db.PointPaymentIntents.AnyAsync(x=>x.CompanyId==owner.Context.CompanyId&&x.SaleDraftId==draftId&&
                        x.Status!=PointPaymentStatus.Rejected&&x.Status!=PointPaymentStatus.Canceled&&x.Status!=PointPaymentStatus.Expired&&x.Status!=PointPaymentStatus.Refunded,ct))return Error(409,"OTHER_GATEWAY_ACTIVE");
                var settings=(await db.CloverGatewaySettings.FromSqlInterpolated($"SELECT * FROM payments_cash.clover_gateway_settings WHERE \"CompanyId\"={owner.Context.CompanyId} AND \"UpdatedAtUtc\"={access.UpdatedAtUtc} FOR UPDATE").AsNoTracking().ToListAsync(ct)).SingleOrDefault();
                var mapping=await db.CloverRegisterSettings.AsNoTracking().SingleOrDefaultAsync(x=>x.CompanyId==owner.Context.CompanyId&&x.BranchId==owner.Context.BranchId&&x.PosTerminalId==owner.TerminalId,ct);
                if(mapping is null||!mapping.Matches(settings)||settings?.IsConnected!=true||settings.MerchantId!=access.MerchantId)return Error(409,"CLOVER_CONFIGURATION_CHANGED");
                intent=new CloverPaymentIntent(owner.Context.CompanyId,owner.Context.BranchId,draftId,shift.Id,owner.Context.UserId,owner.TerminalId.Value,
                    checkoutId,instrumentId,mapping.ClientId,mapping.MerchantId,mapping.DeviceId,mapping.RemoteApplicationId,instrument.Amount,clock.GetUtcNow(),action=="start-qr"?"qr":"card");
                db.CloverPaymentIntents.Add(intent);checkout.LinkClover(instrumentId,intent.Id,clock.GetUtcNow());send=true;
            }
            else intent=existing;
            await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        }
        catch(DbUpdateException){return Error(409,"CLOVER_DEVICE_OR_OPERATION_BUSY");}
        catch(PostgresException ex)when(ex.SqlState is PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected){return Error(409,"PAYMENT_OPERATION_CHANGED");}
        if(intent.Status==CloverPaymentStatus.Rejected||intent.ConfirmedSaleId is not null)return Results.Ok(View(intent,null));
        // Once durable, request cancellation must not lose the outcome or cause a resend.
        CloverBridgeResult? result=null;
        using(var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(80)))
        {
            try{result=await bridge.ExecuteAsync(intent,cloud.Tenant.TenantId,send?"start":action is "start" or "start-qr"?"check":action,access.Token!,decision?.ChallengeId,decision?.Accept,timeout.Token);}
            catch(Exception ex)when(ex is HttpRequestException or TaskCanceledException or JsonException or IOException){ }
        }
        db.ChangeTracker.Clear();
        await using(var tx=await db.Database.BeginTransactionAsync(CancellationToken.None))
        {
            await SaleDraftTransactionLock.AcquireAsync(db,owner.Context.CompanyId,owner.Context.BranchId,draftId,CancellationToken.None);
            intent=await Owned(db,owner,draftId,checkoutId,instrumentId).SingleAsync(CancellationToken.None);
            var evidence=result is null?new CloverPaymentEvidence(intent.ExternalId,intent.MerchantId,intent.DeviceId,null,null,null,false,false,true,null):
                new CloverPaymentEvidence(result.ExternalId,result.MerchantId,result.DeviceId,result.PaymentId,result.AmountCents,result.Currency,result.Retrieved,result.Closed,result.Offline,result.Result);
            try{intent.Observe(result?.Status??"NeedsReconciliation",evidence,result?.Reason??"CONNECTION_UNCERTAIN",clock.GetUtcNow());}
            catch(InvalidOperationException){intent.Observe("NeedsReconciliation",new(intent.ExternalId,intent.MerchantId,intent.DeviceId,null,null,null,false,false,true,null),"PAYMENT_MISMATCH",clock.GetUtcNow());}
            var checkout=await db.SaleCheckouts.Include(x=>x.Instruments).SingleAsync(x=>x.Id==checkoutId,CancellationToken.None);
            checkout.SyncClover(instrumentId,intent.Status,intent.ProviderPaymentId,clock.GetUtcNow());
            await db.SaveChangesAsync(CancellationToken.None);await tx.CommitAsync(CancellationToken.None);
        }
        return Results.Ok(View(intent,result?.Challenge));
    }
    private static object View(CloverPaymentIntent intent,JsonElement? challenge)=>new {intent.Id,intent.Amount,intent.PaymentMode,status=intent.Status.ToString(),approved=intent.Status==CloverPaymentStatus.Approved,
        intent.LastReason,intent.ProviderPaymentId,challenge};
    private static IResult Error(int status,string code)=>Results.Json(new{error=new{code,message="No se pudo completar el cobro Clover"}},statusCode:status);
    public sealed record DecisionRequest(Guid ChallengeId,bool Accept);
}
