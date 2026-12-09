using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
using Carnicerias.Api.Security;
using Microsoft.EntityFrameworkCore;
namespace Carnicerias.Api.Sales;

public static partial class SaleReturnEndpoints
{
    private static async Task<IResult> CreditNoteReceiptAsync(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)
    {
        var returned=await FindReturnAsync(db,accessor,id,ct);if(returned is null)return Error(404,"RETURN_NOT_FOUND");
        if(returned.CreditNoteId is not {} documentId)return Error(409,"RETURN_CREDIT_NOTE_REQUIRED");
        var document=await db.FiscalDocuments.AsNoTracking().Include(d=>d.Snapshot).ThenInclude(s=>s!.VatLines)
            .SingleOrDefaultAsync(d=>d.Id==documentId&&d.SaleReturnId==id&&d.CompanyId==returned.CompanyId&&d.SaleId==returned.SaleId&&d.Status==FiscalDocumentStatus.Authorized,ct);
        if(document?.Snapshot is not {} snapshot||document.Total!=returned.Total||snapshot.Total!=returned.Total||string.IsNullOrWhiteSpace(document.Cae)||string.IsNullOrWhiteSpace(document.IssuerName)||string.IsNullOrWhiteSpace(document.IssuerAddress))return Error(409,"RETURN_CREDIT_NOTE_DATA_INCOMPLETE");
        if(document.VoucherType is not (3 or 8))return Error(409,"RETURN_CREDIT_NOTE_PREVIEW_UNSUPPORTED");
        var original=await db.FiscalDocuments.AsNoTracking().SingleOrDefaultAsync(d=>d.SaleId==returned.SaleId&&d.CompanyId==returned.CompanyId&&d.SaleReturnId==null&&d.Status==FiscalDocumentStatus.Authorized,ct);
        if(original is null||original.VoucherType!=(document.VoucherType==3?1:6))return Error(409,"RETURN_CREDIT_NOTE_DATA_INCOMPLETE");
        var sale=await FindSaleAsync(db,accessor,returned.SaleId,ct);if(sale is null)return Error(404,"RETURN_SALE_NOT_FOUND");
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
}
