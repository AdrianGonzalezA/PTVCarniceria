using System.Data;
using Carnicerias.Api.Customers;
using Carnicerias.Api.Fiscal;
using Carnicerias.Api.Payments;
using Carnicerias.Api.Security;
using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace Carnicerias.Api.Sales;

public static partial class SaleReturnEndpoints
{
    private static async Task<IResult> IssueCreditNoteAsync(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,SaleReturnCreditNoteIssuer issuer,ArcaSimulationState simulation,CancellationToken ct)
    {
        await using var held=await ReturnLockAsync(db,accessor,id,ct);if(held is null)return Error(409,"RETURN_IN_PROGRESS");
        if(await OpenShiftAsync(db,accessor,ct) is null)return Error(409,"RETURN_OPEN_CASH_REQUIRED");
        var returned=await FindReturnAsync(db,accessor,id,ct);if(returned is null)return Error(404,"RETURN_NOT_FOUND");
        try{if(returned.FiscalRequired&&returned.CreditNoteId is null&&simulation.IsDisconnected(returned.CompanyId))return Error(503,"RETURN_ARCA_SIMULATED_DISCONNECTION");}
        catch(ArcaSimulationConfigurationException){return Error(503,"RETURN_ARCA_SIMULATION_UNAVAILABLE");}
        try{await issuer.IssueAsync(returned,ct);}
        catch(FiscalSaleNotReadyException e){return Error(409,e.Code);}
        catch(Exception e)when(e is HttpRequestException or ArcaWsaaFaultException or ArcaWsfeErrorException or System.Security.Cryptography.CryptographicException){return Error(503,"RETURN_FISCAL_UNAVAILABLE");}
        return Results.Ok(await ResponseAsync(db,returned,ct));
    }
    private static async Task<IResult> RefundAsync(Guid id,Guid refundId,RefundConfirmation request,PlatformAccessDbContext db,
        OperationalContextAccessor accessor,TimeProvider time,MercadoPagoSettingsResolver settings,MercadoPagoSaleRefundClient gateway,CancellationToken ct)
    {
        await using var held=await ReturnLockAsync(db,accessor,id,ct);if(held is null)return Error(409,"RETURN_IN_PROGRESS");
        var returned=await FindReturnAsync(db,accessor,id,ct);if(returned is null)return Error(404,"RETURN_NOT_FOUND");
        var refund=returned.Refunds.SingleOrDefault(r=>r.Id==refundId);if(refund is null)return Error(404,"RETURN_REFUND_NOT_FOUND");
        if(refund.Status==SaleReturnRefundStatus.Failed)return Error(409,"RETURN_PROVIDER_FAILED");
        if(refund.Status==SaleReturnRefundStatus.Completed)return Results.Ok(await ResponseAsync(db,returned,ct));
        if(returned.CanceledAtUtc is not null||!returned.FiscalReady)return Error(409,"RETURN_CREDIT_NOTE_REQUIRED");
        if(refund.Method==PaymentMethod.MercadoPago)
        {
            var sale=await FindSaleAsync(db,accessor,returned.SaleId,ct)??throw new InvalidOperationException("RETURN_SALE_NOT_FOUND");
            var payment=sale.Payments.Single(p=>p.Id==refund.SalePaymentId);
            var intents=await db.PointPaymentIntents.AsNoTracking().Where(i=>i.CompanyId==returned.CompanyId&&i.ConfirmedSaleId==sale.Id&&
                (payment.CheckoutInstrumentId!=null?i.CheckoutInstrumentId==payment.CheckoutInstrumentId:i.Amount==payment.AppliedAmount)).Take(2).ToArrayAsync(ct);
            if(intents.Length!=1||intents[0].ProviderOrderId is not {} orderId||intents[0].ProviderPaymentId is not {} paymentId)return Error(409,"RETURN_GATEWAY_REFERENCE_MISSING");
            var token=await settings.AccessTokenAsync(returned.CompanyId,ct);if(token is null)return Error(409,"RETURN_GATEWAY_NOT_CONFIGURED");
            if(refund.ProviderRefundId is null&&refund.StartedAtUtc<time.GetUtcNow().AddHours(-23))return Error(409,"RETURN_PROVIDER_RECONCILIATION_REQUIRED");
            var known=await db.SaleReturnRefunds.Where(r=>r.SalePaymentId==payment.Id&&r.Id!=refund.Id&&r.ProviderRefundId!=null).Select(r=>r.ProviderRefundId!).ToArrayAsync(ct);
            await using(var starting=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct))
            {
                var shift=await LockedOpenShiftAsync(db,accessor,ct);refund.BeginProcessing(time.GetUtcNow(),shift.Id);await db.SaveChangesAsync(ct);await starting.CommitAsync(ct);
            }
            MercadoPagoSaleRefundResult result;
            try
            {
                result=refund.ProviderRefundId is {} providerId?await gateway.CheckAsync(token,orderId,paymentId,refund.Amount,providerId,ct)
                    :await gateway.RequestAsync(token,orderId,paymentId,refund.Amount,payment.AppliedAmount,refund.Id,known,ct);
            }
            catch(Exception e)when(e is HttpRequestException or IOException or System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException or OperationCanceledException)
            {refund.MarkUncertain();await db.SaveChangesAsync(CancellationToken.None);return Error(409,"RETURN_PROVIDER_RECONCILIATION_REQUIRED");}
            refund.RecordProviderRefund(result.Id);
            if(result.Status is "failed" or "canceled"){refund.MarkFailed();await db.SaveChangesAsync(CancellationToken.None);return Results.Ok(await ResponseAsync(db,returned,ct));}
            if(!result.IsCompleted){await db.SaveChangesAsync(CancellationToken.None);return Results.Ok(await ResponseAsync(db,returned,ct));}
            await using var settled=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,CancellationToken.None);
            var currentShift=await LockedOpenShiftAsync(db,accessor,CancellationToken.None);
            refund.Confirm("Mercado Pago · "+result.Id,time.GetUtcNow(),accessor.Context.UserId);
            AddRefundLedger(db,accessor,returned,refund,currentShift,time.GetUtcNow());await db.SaveChangesAsync(CancellationToken.None);await settled.CommitAsync(CancellationToken.None);
        }
        else
        {
            if(!request.ConfirmDelivered||refund.Method!=PaymentMethod.Cash&&request.Reference?.Trim().Length is not (>=3 and <=200))return Error(400,"RETURN_REFUND_CONFIRMATION_REQUIRED");
            await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);var shift=await LockedOpenShiftAsync(db,accessor,ct);
            if(refund.Method==PaymentMethod.Cash)
            {
                var balance=await db.CashLedgerMovements.Where(m=>m.CompanyId==returned.CompanyId&&m.CashierShiftId==shift.Id&&m.Method==PaymentMethod.Cash).SumAsync(m=>m.AmountDelta,ct);
                var reserved=await db.CashWithdrawalRequests.Where(w=>w.CompanyId==returned.CompanyId&&w.CashierShiftId==shift.Id&&w.Status==CashWithdrawalStatus.Pending).SumAsync(w=>w.Amount,ct);
                if(refund.Amount>balance-reserved)return Error(409,"RETURN_CASH_INSUFFICIENT");
            }
            refund.Confirm(refund.Method==PaymentMethod.Cash?"Efectivo entregado al cliente":request.Reference!,time.GetUtcNow(),accessor.Context.UserId);
            AddRefundLedger(db,accessor,returned,refund,shift,time.GetUtcNow());await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        }
        return Results.Ok(await ResponseAsync(db,returned,ct));
    }
    private static async Task<IResult> CompleteAsync(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,TimeProvider time,CancellationToken ct)
    {
        await using var held=await ReturnLockAsync(db,accessor,id,ct);if(held is null)return Error(409,"RETURN_IN_PROGRESS");
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
        var shift=await LockedOpenShiftAsync(db,accessor,ct);var r=await FindReturnAsync(db,accessor,id,ct);if(r is null)return Error(404,"RETURN_NOT_FOUND");
        if(r.CompletedAtUtc is not null)return Results.Ok(await ResponseAsync(db,r,ct));
        if(r.CanceledAtUtc is not null||!r.FiscalReady||r.Refunds.Any(p=>p.Status!=SaleReturnRefundStatus.Completed))return Error(409,"RETURN_NOT_READY");
        var sale=await FindSaleAsync(db,accessor,r.SaleId,ct)??throw new InvalidOperationException("RETURN_SALE_NOT_FOUND");var now=time.GetUtcNow();
        foreach(var group in r.Lines.Where(l=>l.Restock).GroupBy(l=>sale.Lines.Single(s=>s.Id==l.SaleLineId).ProductId))
        {
            var quantity=group.Sum(l=>l.Quantity);var protectedQuantity=0m;
            foreach(var line in group)
            {
                var original=sale.Lines.Single(l=>l.Id==line.SaleLineId);if(original.InventoryPieceId is not {} pieceId)continue;
                var piece=await db.InventoryPieces.SingleOrDefaultAsync(p=>p.Id==pieceId&&p.CompanyId==r.CompanyId&&p.BranchId==r.BranchId,ct);
                if(piece is null||piece.Status!=InventoryPieceStatus.Sold||line.Quantity!=original.Quantity)throw new InvalidOperationException("RETURN_PIECE_NOT_SOLD");
                var active=await db.ActiveInventoryPieceSaleLines().Where(l=>l.InventoryPieceId==pieceId).Select(l=>l.Id).ToArrayAsync(ct);
                if(active.Length!=1||active[0]!=original.Id||!await db.InventoryPieceStateEvents.AnyAsync(e=>e.CompanyId==r.CompanyId&&e.PieceId==pieceId&&e.Kind==InventoryPieceEventKind.SaleConfirmed&&e.SaleDraftId==sale.SourceDraftId,ct))throw new InvalidOperationException("RETURN_PIECE_SOLD_AGAIN");
                piece.ReturnFromSale(now);protectedQuantity+=line.Quantity;
                db.InventoryPieceStateEvents.Add(new InventoryPieceStateEvent(r.CompanyId,r.BranchId,pieceId,InventoryPieceStatus.Sold,InventoryPieceStatus.Available,
                    InventoryPieceEventKind.SaleReturned,sale.SourceDraftId,accessor.Context.UserId,$"Devolución DEV {r.Number}",now));
            }
            var balance=await db.BranchInventoryBalances.SingleOrDefaultAsync(b=>b.CompanyId==r.CompanyId&&b.BranchId==r.BranchId&&b.ProductId==group.Key,ct);
            if(balance is null){balance=new BranchInventoryBalance(r.CompanyId,r.BranchId,group.Key);db.BranchInventoryBalances.Add(balance);}
            if(balance.IsReconciliationLocked(now))throw new InvalidOperationException("RETURN_STOCK_LOCKED");
            balance.SetQuantities(balance.OnHand+quantity,balance.Reserved,protectedOnHand:balance.ProtectedOnHand+protectedQuantity,allowGenericDeficit:true);
            db.InventoryMovements.Add(new InventoryMovement(r.CompanyId,r.BranchId,group.Key,accessor.Context.UserId,group.OrderBy(line=>line.Id).First().Id,InventoryMovementKind.SaleReturn,quantity,$"Devolución DEV {r.Number}",now));
        }
        if(r.AccountAmount>0)
        {
            if(sale.CustomerId is not {} customerId)throw new InvalidOperationException("RETURN_ACCOUNT_CUSTOMER_REQUIRED");
            var charge=await db.EffectiveCustomerSaleCharges().Where(c=>c.CompanyId==r.CompanyId&&c.SaleId==r.SaleId).SumAsync(c=>(decimal?)c.Amount,ct)??0;
            var paid=await db.CustomerCollectionAllocations.Where(a=>a.CompanyId==r.CompanyId&&a.SaleId==r.SaleId&&!a.Receipt.IsVoided).SumAsync(a=>(decimal?)a.Amount,ct)??0;
            var debt=Math.Min(r.AccountAmount,Math.Max(0,charge-paid));db.CustomerSaleReturnCredits.Add(new(r.CompanyId,customerId,r.SaleId,r.Id,debt,r.AccountAmount-debt,now));
        }
        r.Complete(now,accessor.Context.UserId,shift.Id);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        return Results.Ok(await ResponseAsync(db,r,ct));
    }
    private static async Task<IResult> CancelAsync(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,TimeProvider time,CancellationToken ct)
    {
        await using var held=await ReturnLockAsync(db,accessor,id,ct);if(held is null)return Error(409,"RETURN_IN_PROGRESS");
        var r=await FindReturnAsync(db,accessor,id,ct);if(r is null)return Error(404,"RETURN_NOT_FOUND");
        if(r.CanceledAtUtc is not null)return Results.Ok(await ResponseAsync(db,r,ct));
        if(await db.FiscalDocuments.AnyAsync(d=>d.CompanyId==r.CompanyId&&d.SaleReturnId==r.Id&&d.Status!=FiscalDocumentStatus.Rejected,ct))return Error(409,"RETURN_CANNOT_CANCEL");
        if(await OpenShiftAsync(db,accessor,ct) is null)return Error(409,"RETURN_OPEN_CASH_REQUIRED");
        r.Cancel(time.GetUtcNow(),accessor.Context.UserId);await db.SaveChangesAsync(ct);return Results.Ok(await ResponseAsync(db,r,ct));
    }
    private static Task<FiscalIssuanceLock?> ReturnLockAsync(PlatformAccessDbContext db,OperationalContextAccessor accessor,Guid id,CancellationToken ct)
        =>FiscalIssuanceLock.TryAcquireAsync(db,"return:"+accessor.Context.CompanyId.ToString("N")+":"+id.ToString("N"),0,0,ct);
    private static async Task<CashierShift> LockedOpenShiftAsync(PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)
    {
        if(accessor.TerminalId is null)throw new InvalidOperationException("RETURN_TERMINAL_REQUIRED");
        return await db.CashierShifts.FromSqlInterpolated($"SELECT * FROM payments_cash.cashier_shifts WHERE \"CompanyId\"={accessor.Context.CompanyId} AND \"BranchId\"={accessor.Context.BranchId} AND \"CashierId\"={accessor.Context.UserId} AND \"PosTerminalId\"={accessor.TerminalId} AND \"Status\"=0 FOR UPDATE")
            .SingleOrDefaultAsync(ct)??throw new InvalidOperationException("RETURN_OPEN_CASH_REQUIRED");
    }
    private static void AddRefundLedger(PlatformAccessDbContext db,OperationalContextAccessor accessor,SaleReturn r,SaleReturnRefund refund,CashierShift shift,DateTimeOffset now)
        =>db.CashLedgerMovements.Add(new CashLedgerMovement(r.CompanyId,r.BranchId,shift.Id,accessor.Context.UserId,refund.Id,refund.Method,CashLedgerMovementKind.SaleReturnRefund,-refund.Amount,now,r.SaleId,accessor.TerminalId));
    private sealed record RefundConfirmation(bool ConfirmDelivered=false,string? Reference=null);
}
