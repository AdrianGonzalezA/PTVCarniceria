using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace Carnicerias.Api.Sales;

public static class StoredReceiptBuilder
{
    public static bool CanPrintInternalNote(SaleReturn returned, ConfirmedSale sale) =>
        !returned.FiscalRequired && sale.DocumentType == SaleDocumentType.NonFiscalTicket &&
        returned.CompanyId == sale.CompanyId && returned.BranchId == sale.BranchId &&
        returned.SaleId == sale.Id && returned.CompletedAtUtc is not null && returned.CanceledAtUtc is null;

    public static async Task<IResult> InternalNoteAsync(Guid companyId, Guid? branchId, Guid id,
        PlatformAccessDbContext db, CancellationToken ct)
    {
        var returned=await db.SaleReturns.AsNoTracking().AsSplitQuery().Include(r=>r.Lines).Include(r=>r.Refunds)
            .SingleOrDefaultAsync(r=>r.Id==id&&r.CompanyId==companyId&&(!branchId.HasValue||r.BranchId==branchId),ct);
        if(returned is null)return Error(404,"RETURN_NOT_FOUND");
        var sale=await db.ConfirmedSales.AsNoTracking().Include(s=>s.Lines)
            .SingleOrDefaultAsync(s=>s.Id==returned.SaleId&&s.CompanyId==companyId&&s.BranchId==returned.BranchId,ct);
        if(sale is null)return Error(404,"RETURN_SALE_NOT_FOUND");
        if(!CanPrintInternalNote(returned,sale))return Error(409,"RETURN_INTERNAL_NOTE_NOT_READY");
        var branch=await db.Branches.Where(b=>b.CompanyId==companyId&&b.Id==returned.BranchId).Select(b=>b.Name).SingleAsync(ct);
        var terminal=await db.PosTerminals.Where(t=>t.CompanyId==companyId&&t.Id==returned.PosTerminalId).Select(t=>t.Name).SingleAsync(ct);
        var actor=returned.CompletedByUserId??returned.CashierId;
        var cashier=await db.Users.Where(u=>u.Id==actor).Select(u=>u.Username).SingleAsync(ct);
        return Results.Ok(new{branch,terminal,cashier,fiscal=(object?)null,
            internalNote=new{returnId=returned.Id,returned.Number,returned.Reason},
            sale=new{ id=sale.Id,returned.Total,confirmedAtUtc=returned.CompletedAtUtc,documentType="nonFiscalTicket",
                changeAmount=0m,accountChargeAmount=returned.AccountAmount,creditAppliedAmount=0m,discountAmount=0m,
                customerCode=sale.CustomerCode,customerName=sale.RecipientName??sale.CustomerName,
                lines=returned.Lines.Select(line=>{var source=sale.Lines.Single(l=>l.Id==line.SaleLineId);return new{
                    code=source.ProductCode,name=source.ProductName,source.Unit,line.Quantity,
                    unitPrice=line.Total/line.Quantity,lineTotal=line.Total,source.PieceIdentifier,pieceCount=line.Quantity==source.Quantity?source.PieceCount:null};}),
                payments=returned.Refunds.GroupBy(p=>p.Method).Select(g=>new{method=MethodCode(g.Key),tenderedAmount=g.Sum(p=>p.Amount),appliedAmount=g.Sum(p=>p.Amount)})
            }});
    }
    public static async Task<IResult> CreditNoteAsync(Guid companyId,Guid? branchId,Guid id,PlatformAccessDbContext db,CancellationToken ct)
    {
        var returned=await db.SaleReturns.AsNoTracking().AsSplitQuery().Include(r=>r.Lines).Include(r=>r.Refunds).SingleOrDefaultAsync(r=>r.Id==id&&r.CompanyId==companyId&&(!branchId.HasValue||r.BranchId==branchId),ct);if(returned is null)return Error(404,"RETURN_NOT_FOUND");
        if(returned.CreditNoteId is not {} documentId)return Error(409,"RETURN_CREDIT_NOTE_REQUIRED");
        var document=await db.FiscalDocuments.AsNoTracking().Include(d=>d.Snapshot).ThenInclude(s=>s!.VatLines)
            .SingleOrDefaultAsync(d=>d.Id==documentId&&d.SaleReturnId==id&&d.CompanyId==returned.CompanyId&&d.SaleId==returned.SaleId&&d.Status==FiscalDocumentStatus.Authorized,ct);
        if(document?.Snapshot is not {} snapshot||document.Total!=returned.Total||snapshot.Total!=returned.Total||string.IsNullOrWhiteSpace(document.Cae)||string.IsNullOrWhiteSpace(document.IssuerName)||string.IsNullOrWhiteSpace(document.IssuerAddress))return Error(409,"RETURN_CREDIT_NOTE_DATA_INCOMPLETE");
        if(document.VoucherType is not (3 or 8))return Error(409,"RETURN_CREDIT_NOTE_PREVIEW_UNSUPPORTED");
        var original=await db.FiscalDocuments.AsNoTracking().SingleOrDefaultAsync(d=>d.SaleId==returned.SaleId&&d.CompanyId==returned.CompanyId&&d.SaleReturnId==null&&d.Status==FiscalDocumentStatus.Authorized,ct);
        if(original is null||original.VoucherType!=(document.VoucherType==3?1:6))return Error(409,"RETURN_CREDIT_NOTE_DATA_INCOMPLETE");
        var sale=await db.ConfirmedSales.AsNoTracking().AsSplitQuery().Include(s=>s.Lines).Include(s=>s.Payments).SingleOrDefaultAsync(s=>s.Id==returned.SaleId&&s.CompanyId==companyId&&s.BranchId==returned.BranchId,ct);if(sale is null)return Error(404,"RETURN_SALE_NOT_FOUND");
        var branch=await db.Branches.AsNoTracking().Where(b=>b.CompanyId==returned.CompanyId&&b.Id==returned.BranchId).Select(b=>b.Name).SingleAsync(ct);
        var terminal=await db.PosTerminals.AsNoTracking().Where(t=>t.CompanyId==returned.CompanyId&&t.Id==returned.PosTerminalId).Select(t=>t.Name).SingleAsync(ct);
        var cashier=await db.Users.AsNoTracking().Where(u=>u.Id==returned.CashierId).Select(u=>u.Username).SingleAsync(ct);
        return Results.Ok(new
        {
            branch,terminal,cashier,
            creditNote=new{returnId=returned.Id,returned.Number,returned.Reason,originalVoucherType=original.VoucherType,originalPointOfSale=original.PointOfSale,originalNumber=original.Number,originalIssueDate=original.IssueDate},
            sale=new
            {
                id=sale.Id,returned.Total,confirmedAtUtc=document.AuthorizedAtUtc??document.CreatedAtUtc,documentType="electronicInvoice",changeAmount=0m,accountChargeAmount=returned.AccountAmount,creditAppliedAmount=0m,discountAmount=0m,
                customerCode=sale.CustomerCode??sale.CustomerId?.ToString(),customerName=sale.CustomerName??sale.RecipientName,
                sale.FiscalCustomerCode,sale.RecipientLocality,sale.RecipientProvince,
                lines=returned.Lines.Select(line=>{var source=sale.Lines.Single(l=>l.Id==line.SaleLineId);return new{code=source.ProductCode,name=source.ProductName,source.Unit,line.Quantity,source.UnitPrice,lineTotal=line.Total,netAfterDiscount=line.Total,line.TaxableBase,line.TaxAmount,line.TaxRatePercent,taxTreatment=line.TaxTreatment switch{SaleTaxTreatment.Taxed=>"taxed",SaleTaxTreatment.Exempt=>"exempt",SaleTaxTreatment.NotTaxed=>"notTaxed",_=>null},source.PieceIdentifier};}),
                payments=returned.Refunds.GroupBy(p=>p.Method).Select(g=>new{method=MethodCode(g.Key),tenderedAmount=g.Sum(p=>p.Amount),appliedAmount=g.Sum(p=>p.Amount)})
            },
            fiscal=new
            {
                saleId=sale.Id,status="Authorized",saleDocumentType="ElectronicInvoice",document.IssuerCuit,document.IssuerName,document.IssuerAddress,document.IssuerIibb,issuerActivityStartDate=document.IssuerActivityStartDate??(document.IssuerCuit==original.IssuerCuit?original.IssuerActivityStartDate:null),document.PointOfSale,document.VoucherType,document.Number,document.IssueDate,document.Total,
                receiverName=sale.RecipientName,receiverAddress=sale.RecipientAddress,receiverTaxStatus=sale.RecipientTaxStatus switch{SaleRecipientTaxStatus.Registered=>"registered",SaleRecipientTaxStatus.SmallTaxpayer=>"smallTaxpayer",SaleRecipientTaxStatus.Exempt=>"exempt",_=>"finalConsumer"},document.ReceiverDocumentType,document.ReceiverDocumentNumber,
                vatBreakdown=snapshot.VatLines.OrderBy(v=>v.ArcaRateCode).Select(v=>new{v.RatePercent,v.TaxableBase,v.TaxAmount}),snapshot.ExemptAmount,snapshot.NotTaxedAmount,document.Cae,document.CaeExpiry,errorCodes=(string?)null
            }
        });
    }
    public static async Task<IResult> SaleAsync(Guid companyId,Guid id,PlatformAccessDbContext db,CancellationToken ct)
    {
        var sale=await db.ConfirmedSales.AsNoTracking().AsSplitQuery().Include(s=>s.Lines).Include(s=>s.Payments).SingleOrDefaultAsync(s=>s.Id==id&&s.CompanyId==companyId,ct);
        if(sale is null)return Error(404,"SALE_NOT_FOUND");
        var fiscal=await db.FiscalDocuments.AsNoTracking().Include(d=>d.Snapshot).ThenInclude(s=>s!.VatLines).SingleOrDefaultAsync(d=>d.CompanyId==companyId&&d.SaleId==id&&d.SaleReturnId==null&&d.Status==FiscalDocumentStatus.Authorized,ct);
        if(sale.DocumentType!=SaleDocumentType.NonFiscalTicket&&fiscal is null)return Error(409,"RECEIPT_NOT_AUTHORIZED");
        if(fiscal is not null&&(fiscal.Snapshot is null||fiscal.Snapshot.Total!=fiscal.Total||string.IsNullOrWhiteSpace(fiscal.Cae)||fiscal.CaeExpiry is null||fiscal.Total!=sale.Total||string.IsNullOrWhiteSpace(fiscal.IssuerName)||string.IsNullOrWhiteSpace(fiscal.IssuerAddress)||fiscal.VoucherType is not(1 or 6)||sale.DiscountAmount>0&&sale.Lines.Any(l=>l.NetAfterDiscount is null)||fiscal.VoucherType==1&&sale.Lines.Any(l=>l.NetAfterDiscount is null||l.TaxableBase is null||l.TaxAmount is null)))return Error(409,"RECEIPT_FISCAL_DATA_INCOMPLETE");
        var branch=await db.Branches.Where(b=>b.CompanyId==companyId&&b.Id==sale.BranchId).Select(b=>b.Name).FirstOrDefaultAsync(ct)??"Sucursal";
        var terminal=await db.PosTerminals.Where(t=>t.CompanyId==companyId&&t.Id==sale.PosTerminalId).Select(t=>t.Name).FirstOrDefaultAsync(ct)??"Caja histórica";
        var cashier=await db.Users.Where(u=>u.Id==sale.CashierId).Select(u=>u.Username).FirstOrDefaultAsync(ct)??"Cajero histórico";
        return Results.Ok(new{branch,terminal,cashier,sale=new
        {
            sale.Id,sale.Total,sale.ConfirmedAtUtc,documentType=sale.DocumentType switch{SaleDocumentType.ElectronicInvoice=>"electronicInvoice",SaleDocumentType.FiscalTicket=>"fiscalTicket",_=>"nonFiscalTicket"},
            changeAmount=sale.Payments.Where(p=>p.Method==PaymentMethod.Cash).Sum(p=>p.TenderedAmount-p.AppliedAmount),sale.AccountChargeAmount,sale.CreditAppliedAmount,sale.DiscountAmount,sale.DiscountReason,
            sale.CustomerId,sale.CustomerCode,sale.CustomerName,sale.FiscalCustomerCode,sale.PurchaseOrderNumber,sale.RecipientLocality,sale.RecipientProvince,
            lines=sale.Lines.OrderBy(l=>l.ProductName).ThenBy(l=>l.PieceIdentifier).Select(l=>new{code=l.ProductCode,name=l.ProductName,l.Unit,l.Quantity,l.UnitPrice,l.LineTotal,l.NetAfterDiscount,l.TaxableBase,l.TaxAmount,l.TaxRatePercent,taxTreatment=l.TaxTreatment switch{SaleTaxTreatment.Taxed=>"taxed",SaleTaxTreatment.Exempt=>"exempt",SaleTaxTreatment.NotTaxed=>"notTaxed",_=>null},l.PieceIdentifier,l.PieceCount}),
            payments=sale.Payments.Select(p=>new{method=MethodCode(p.Method),p.TenderedAmount,p.AppliedAmount})
        },fiscal=fiscal is null?null:FiscalData(fiscal,sale)});
    }
    private static object FiscalData(FiscalDocument document,ConfirmedSale sale)
    {
        var snapshot=document.Snapshot!;
        return new{saleId=sale.Id,status="Authorized",saleDocumentType=sale.DocumentType.ToString(),document.IssuerCuit,document.IssuerName,document.IssuerAddress,document.IssuerIibb,document.IssuerActivityStartDate,document.PointOfSale,document.VoucherType,document.Number,document.IssueDate,document.Total,
            receiverName=sale.RecipientName,receiverAddress=sale.RecipientAddress,receiverTaxStatus=sale.RecipientTaxStatus switch{SaleRecipientTaxStatus.Registered=>"registered",SaleRecipientTaxStatus.SmallTaxpayer=>"smallTaxpayer",SaleRecipientTaxStatus.Exempt=>"exempt",_=>"finalConsumer"},document.ReceiverDocumentType,document.ReceiverDocumentNumber,
            vatBreakdown=snapshot.VatLines.OrderBy(v=>v.ArcaRateCode).Select(v=>new{v.RatePercent,v.TaxableBase,v.TaxAmount}),snapshot.ExemptAmount,snapshot.NotTaxedAmount,document.Cae,document.CaeExpiry,errorCodes=(string?)null};
    }
    private static string MethodCode(PaymentMethod method)=>method switch{PaymentMethod.Cash=>"cash",PaymentMethod.Debit=>"debit",PaymentMethod.Credit=>"credit",PaymentMethod.Transfer=>"transfer",PaymentMethod.Cheque=>"cheque",PaymentMethod.MercadoPago=>"mercadoPago",_=>throw new ArgumentOutOfRangeException(nameof(method))};
    private static IResult Error(int status,string code)=>Results.Json(new{error=new{code,message="No se pudo recuperar el comprobante guardado"}},statusCode:status);
}
