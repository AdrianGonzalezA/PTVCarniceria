using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
namespace Carnicerias.ArchitectureTests;

public sealed class SaleReturnCalculationTests
{
    private static ConfirmedSaleLine Line(decimal quantity=3,decimal price=10m,ProductSaleMode mode=ProductSaleMode.Unit)
        =>new(Guid.NewGuid(),Guid.NewGuid(),"001","Artículo","u",mode,quantity,price);
    [Fact] public void PartialReturnsUseOriginalPriceAndCompleteTheExactRemainder()
    {
        var line=Line(3,3.33m);var first=SaleReturnCalculation.Line(line,1,false,[]);
        var last=SaleReturnCalculation.Line(line,2,false,[first]);
        Assert.Equal(3.33m,first.Total);Assert.Equal(6.66m,last.Total);
        Assert.Equal(line.LineTotal,first.Total+last.Total);
    }
    [Fact] public void RejectsOverReturnAndFractionalUnits()
    {
        var line=Line();var previous=SaleReturnCalculation.Line(line,2,false,[]);
        Assert.Throws<ArgumentException>(()=>SaleReturnCalculation.Line(line,2,false,[previous]));
        Assert.Throws<ArgumentException>(()=>SaleReturnCalculation.Line(line,0.5m,false,[]));
        Assert.Throws<ArgumentException>(()=>SaleReturnCalculation.Line(line,0,false,[]));
    }
    [Fact] public void DiscountAndVatAreReturnedFromTheOriginalSnapshot()
    {
        var line=Line(3,40.33m);var rule=new ProductTaxRule(line.CompanyId,line.ProductId,SaleTaxTreatment.Taxed,21m,Guid.NewGuid(),DateTimeOffset.UtcNow);
        var amount=SaleAmountCalculator.Calculate([new SaleAmountInput(line.Id,3,40.33m,0,SaleTaxTreatment.Taxed,21m)],0.99m).Lines[0];
        line.SetAmountSnapshot(amount,rule);var previous=new List<ReturnLineAmounts>();
        for(var i=0;i<3;i++)previous.Add(SaleReturnCalculation.Line(line,1,false,previous));
        Assert.Equal(120m,previous.Sum(l=>l.Total));Assert.Equal(line.TaxableBase,previous.Sum(l=>l.TaxableBase));
        Assert.Equal(line.TaxAmount,previous.Sum(l=>l.TaxAmount));Assert.All(previous,l=>Assert.Equal(l.Total,l.TaxableBase+l.TaxAmount));
    }
    [Theory]
    [InlineData(1.21)]
    [InlineData(1.99)]
    [InlineData(12.34)]
    public void ManyTinyWeightReturnsKeepVatNonnegativeAndExact(decimal price)
    {
        var line=Line(1m,price,ProductSaleMode.Weight);var rule=new ProductTaxRule(line.CompanyId,line.ProductId,SaleTaxTreatment.Taxed,21m,Guid.NewGuid(),DateTimeOffset.UtcNow);
        line.SetAmountSnapshot(SaleAmountCalculator.Calculate([new SaleAmountInput(line.Id,1,price,0,SaleTaxTreatment.Taxed,21m)],0).Lines[0],rule);
        var previous=new List<ReturnLineAmounts>();for(var i=0;i<100;i++)previous.Add(SaleReturnCalculation.Line(line,0.01m,false,previous));
        Assert.Equal(price,previous.Sum(l=>l.Total));Assert.Equal(line.TaxAmount,previous.Sum(l=>l.TaxAmount));Assert.All(previous,l=>Assert.True(l.TaxAmount>=0));
    }
    [Fact] public void RejectsDuplicateChoicesAndChangedPaymentLimits()
    {
        var id=Guid.NewGuid();Assert.Throws<ArgumentException>(()=>SaleReturnCalculation.ValidatePayment(10m,8m,3m));
        SaleReturnCalculation.ValidatePayment(10m,8m,2m);
        Assert.Throws<ArgumentException>(()=>SaleReturnCalculation.ValidateChoices([id,id]));
    }
    [Fact] public void WeightRoundingReconcilesSmallReturns()
    {
        var line=Line(0.003m,10000m,ProductSaleMode.Weight);var first=SaleReturnCalculation.Line(line,0.001m,false,[]);
        var second=SaleReturnCalculation.Line(line,0.001m,false,[first]);
        var third=SaleReturnCalculation.Line(line,0.001m,false,[first,second]);
        Assert.Equal(30m,first.Total+second.Total+third.Total);
        Assert.Throws<ArgumentException>(()=>SaleReturnCalculation.Line(line,0.0001m,false,[]));
    }
}
