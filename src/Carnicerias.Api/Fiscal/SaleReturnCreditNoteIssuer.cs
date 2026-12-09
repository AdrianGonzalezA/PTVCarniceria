using Carnicerias.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace Carnicerias.Api.Fiscal;

/// <summary>Uses the same homologation numbering lock as invoices; never changes a payment or stock.</summary>
public sealed class SaleReturnCreditNoteIssuer(PlatformAccessDbContext db,ArcaSettingsResolver settingsResolver,
    ArcaHomologationTicketProvider tickets,ArcaWsfeClient wsfe,TimeProvider time)
{
    public async Task IssueAsync(SaleReturn returned,CancellationToken ct)
    {
        if(!returned.FiscalRequired||returned.CreditNoteId is not null)return;
        if(returned.CanceledAtUtc is not null)throw new InvalidOperationException("RETURN_CANCELED");
        var original=await db.FiscalDocuments.AsNoTracking().Include(d=>d.Snapshot).ThenInclude(s=>s!.VatLines)
            .SingleOrDefaultAsync(d=>d.CompanyId==returned.CompanyId&&d.SaleId==returned.SaleId&&d.SaleReturnId==null&&d.Status==FiscalDocumentStatus.Authorized,ct)
            ??throw new InvalidOperationException("RETURN_ORIGINAL_FISCAL_DOCUMENT_REQUIRED");
        var settings=await settingsResolver.ResolveAsync(returned.CompanyId,ct);
        if(!settings.IsConfigured||settings.IssuerCuit!=original.IssuerCuit)throw new InvalidOperationException("RETURN_ISSUER_CONFIGURATION_CHANGED");
        var type=original.VoucherType switch{1=>3,6=>8,11=>13,_=>throw new InvalidOperationException("RETURN_ORIGINAL_TYPE_UNSUPPORTED")};
        var ticket=await tickets.GetAsync(settings,ct);
        await using var sequenceLock=await FiscalIssuanceLock.TryAcquireAsync(db,settings.IssuerCuit,settings.PointOfSale,type,ct);
        if(sequenceLock is null)throw new InvalidOperationException("RETURN_FISCAL_REQUEST_IN_PROGRESS");
        var current=await db.FiscalDocuments.Where(d=>d.CompanyId==returned.CompanyId&&d.SaleReturnId==returned.Id)
            .OrderByDescending(d=>d.CreatedAtUtc).FirstOrDefaultAsync(ct);
        if(current?.Status==FiscalDocumentStatus.Authorized){returned.AuthorizeCreditNote(current.Id);await db.SaveChangesAsync(ct);return;}
        if(current?.Status==FiscalDocumentStatus.Prepared)
        {
            if(current.CreatedAtUtc>time.GetUtcNow().AddMinutes(-1))throw new InvalidOperationException("RETURN_FISCAL_REQUEST_IN_PROGRESS");
            current.RequireReconciliation();await db.SaveChangesAsync(CancellationToken.None);
        }
        if(current?.Status==FiscalDocumentStatus.NeedsReconciliation)
        {
            if(current.IssuerCuit!=settings.IssuerCuit||current.PointOfSale!=settings.PointOfSale)throw new InvalidOperationException("RETURN_FISCAL_RECONCILIATION_PENDING");
            var confirmedAbsent=false;
            try{await wsfe.ConsultAsync(ticket,current.PointOfSale,current.VoucherType,current.Number,ct);}
            catch(ArcaWsfeErrorException e)when(e.Codes.SequenceEqual([602]))
            {
                var last=await wsfe.GetLastAuthorizedAsync(ticket,current.PointOfSale,current.VoucherType,ct);
                confirmedAbsent=FiscalDocumentEndpoints.CanConfirmNotIssued(current,e.Codes,last,time.GetUtcNow());
            }
            if(!confirmedAbsent)throw new InvalidOperationException("RETURN_FISCAL_RECONCILIATION_PENDING");
            current.ConfirmNotIssued();await db.SaveChangesAsync(CancellationToken.None);
        }
        if(current?.Status==FiscalDocumentStatus.Rejected&&current.ErrorCodes?.Split(',').Any(c=>c is "10016" or "602")!=true)return;
        var lastNumber=await wsfe.GetLastAuthorizedAsync(ticket,settings.PointOfSale,type,ct);
        if(lastNumber>=99999999)throw new InvalidOperationException("RETURN_FISCAL_NUMBER_EXHAUSTED");
        if(await db.FiscalDocuments.AnyAsync(d=>d.IssuerCuit==settings.IssuerCuit&&d.PointOfSale==settings.PointOfSale&&d.VoucherType==type&&d.Number==lastNumber+1&&d.Status!=FiscalDocumentStatus.Rejected,ct))
            throw new InvalidOperationException("RETURN_FISCAL_SEQUENCE_PENDING");
        var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(),TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires")).DateTime);
        var request=FiscalReturnRequestBuilder.Build(returned,original,settings.PointOfSale,lastNumber+1,today);
        var attempt=new FiscalDocument(returned.CompanyId,returned.SaleId,settings.IssuerCuit,request.PointOfSale,type,request.Number,today,
            returned.Total,request.ReceiverDocumentType,request.ReceiverDocumentNumber,time.GetUtcNow(),settings.IssuerName,settings.IssuerAddress,settings.IssuerIibb,issuerActivityStartDate:DateOnly.TryParseExact(settings.IssuerActivityStartDate,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var activityStartDate)?activityStartDate:null,saleReturnId:returned.Id);
        attempt.AttachSnapshot(FiscalSnapshotFactory.Create(attempt,request));db.FiscalDocuments.Add(attempt);await db.SaveChangesAsync(ct);
        ArcaCaeResult result;
        try{result=await wsfe.RequestCaeAsync(ticket,request,ct);}
        catch(ArcaWsfeRejectionException e){attempt.Reject(e.Codes);await db.SaveChangesAsync(CancellationToken.None);return;}
        catch(Exception){attempt.RequireReconciliation();await db.SaveChangesAsync(CancellationToken.None);throw new InvalidOperationException("RETURN_FISCAL_RECONCILIATION_PENDING");}
        attempt.Authorize(result.PointOfSale,result.VoucherType,result.Number,result.Cae,result.Expiry,time.GetUtcNow());
        returned.AuthorizeCreditNote(attempt.Id);await db.SaveChangesAsync(CancellationToken.None);
    }
}
