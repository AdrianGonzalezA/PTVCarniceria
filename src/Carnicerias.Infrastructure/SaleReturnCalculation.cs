using Carnicerias.Domain.Sales;
namespace Carnicerias.Infrastructure;

public sealed record ReturnLineAmounts(Guid SaleLineId, decimal Quantity, bool Restock,
    decimal Total, decimal TaxableBase, decimal TaxAmount, SaleTaxTreatment? TaxTreatment, decimal? TaxRatePercent);

/// <summary>Returns use cumulative rounding of the immutable sale amounts, never current catalog prices.</summary>
public static class SaleReturnCalculation
{
    public static ReturnLineAmounts Line(ConfirmedSaleLine original, decimal quantity, bool restock,
        IReadOnlyCollection<ReturnLineAmounts> previous)
    {
        var prior=previous.Where(p=>p.SaleLineId==original.Id).ToArray();
        var usedQuantity=prior.Sum(p=>p.Quantity);
        if(quantity<=0||decimal.Round(quantity,3)!=quantity||original.Quantity<=0||
            original.SaleMode==ProductSaleMode.Unit&&decimal.Truncate(quantity)!=quantity||
            usedQuantity+quantity>original.Quantity||
            restock&&original.InventoryPieceId is not null&&(quantity!=original.Quantity||usedQuantity!=0))
            throw new ArgumentException("RETURN_QUANTITY_INVALID");
        var cumulative=(usedQuantity+quantity)/original.Quantity;
        var total=Round((original.NetAfterDiscount??original.LineTotal)*cumulative)-prior.Sum(p=>p.Total);
        if(total<=0)throw new ArgumentException("RETURN_AMOUNT_TOO_SMALL");
        var taxable=0m;var tax=0m;
        if(original.TaxTreatment==SaleTaxTreatment.Taxed)
        {
            if(original.TaxableBase is null||original.TaxAmount is null)throw new ArgumentException("RETURN_TAX_SNAPSHOT_REQUIRED");
            var remainingBase=original.TaxableBase.Value-prior.Sum(p=>p.TaxableBase);
            var remainingTax=original.TaxAmount.Value-prior.Sum(p=>p.TaxAmount);
            var minimumTax=Math.Max(0,total-remainingBase);var maximumTax=Math.Min(total,remainingTax);
            if(minimumTax>maximumTax)throw new ArgumentException("RETURN_TAX_ROUNDING_INVALID");
            tax=Math.Clamp(Round(original.TaxAmount.Value*cumulative)-prior.Sum(p=>p.TaxAmount),minimumTax,maximumTax);
            taxable=total-tax;
        }
        return new(original.Id,quantity,restock,total,taxable,tax,original.TaxTreatment,original.TaxRatePercent);
    }
    public static void ValidatePayment(decimal original,decimal alreadyReturned,decimal requested)
    {
        if(requested<=0||decimal.Round(requested,2)!=requested||alreadyReturned<0||requested+alreadyReturned>original)
            throw new ArgumentException("RETURN_PAYMENT_LIMIT");
    }
    public static void ValidateChoices(IReadOnlyCollection<Guid> ids)
    {
        if(ids.Count is <1 or >100||ids.Any(id=>id==Guid.Empty)||ids.Distinct().Count()!=ids.Count)
            throw new ArgumentException("RETURN_DUPLICATE_OR_INVALID_CHOICES");
    }
    private static decimal Round(decimal value)=>decimal.Round(value,2,MidpointRounding.AwayFromZero);
}
