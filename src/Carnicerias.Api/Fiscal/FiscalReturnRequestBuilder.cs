using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
namespace Carnicerias.Api.Fiscal;

public static class FiscalReturnRequestBuilder
{
    public static ArcaCaeRequest Build(SaleReturn returned,FiscalDocument original,int pointOfSale,long number,DateOnly date)
    {
        if(returned.SaleId!=original.SaleId||returned.CompanyId!=original.CompanyId||original.SaleReturnId is not null||
            original.Status!=FiscalDocumentStatus.Authorized||original.Snapshot is null||returned.CanceledAtUtc is not null||
            !returned.FiscalRequired||returned.Lines.Any(l=>l.TaxTreatment is null))
            throw new FiscalSaleNotReadyException("RETURN_ORIGINAL_FISCAL_DOCUMENT_REQUIRED");
        var type=original.VoucherType switch{1=>3,6=>8,11=>13,_=>throw new FiscalSaleNotReadyException("RETURN_ORIGINAL_TYPE_UNSUPPORTED")};
        var vat=returned.Lines.Where(l=>l.TaxTreatment==SaleTaxTreatment.Taxed).GroupBy(l=>l.TaxRatePercent)
            .Select(g=>new ArcaVatAmount(g.Key switch{0m=>3,10.5m=>4,21m=>5,27m=>6,_=>throw new FiscalSaleNotReadyException("UNMAPPED_VAT_RATE")},g.Sum(l=>l.TaxableBase),g.Sum(l=>l.TaxAmount))).ToArray();
        return new(pointOfSale,type,number,date,original.ReceiverDocumentType,original.ReceiverDocumentNumber,
            original.Snapshot.ReceiverVatConditionCode,returned.Total,vat.Sum(v=>v.TaxableBase),
            returned.Lines.Where(l=>l.TaxTreatment==SaleTaxTreatment.Exempt).Sum(l=>l.Total),
            returned.Lines.Where(l=>l.TaxTreatment==SaleTaxTreatment.NotTaxed).Sum(l=>l.Total),vat,
            new(original.VoucherType,original.PointOfSale,original.Number,original.IssuerCuit,original.IssueDate));
    }
}
