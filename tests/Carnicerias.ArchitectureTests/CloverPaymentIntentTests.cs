using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
namespace Carnicerias.ArchitectureTests;
public sealed class CloverPaymentIntentTests
{
    private static CloverPaymentIntent NewIntent()=>new(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),
        Guid.NewGuid(),Guid.NewGuid(),"M4M8RHAJWQ3H2","PBZBS7GECFJS1","device","HWCMN9R9PCEJG.M4M8RHAJWQ3H2",123.45m,DateTimeOffset.UtcNow);
    private static CloverPaymentEvidence Evidence(CloverPaymentIntent i)=>new(i.ExternalId,i.MerchantId,i.DeviceId,"PAYMENT123456",12345,"ARS",true,true,false,"SUCCESS");
    [Fact] public void SubmissionHasStableReferencesBeforeAnyProviderCall()
    {
        var i=NewIntent();var id=i.ExternalId;
        i.Observe("NeedsReconciliation",new(id,i.MerchantId,i.DeviceId,null,null,null,false,false,true,null),"CONNECTION_UNCERTAIN",DateTimeOffset.UtcNow);
        Assert.Equal(id,i.ExternalId);Assert.Equal(i.Id.ToString("N"),id);Assert.Equal(12,i.ExternalReferenceId.Length);
        Assert.Equal(12345,i.AmountCents);Assert.Equal(CloverPaymentStatus.NeedsReconciliation,i.Status);
    }
    [Fact] public void ApprovalRequiresIndependentExactOnlineClosedEvidence()
    {
        var i=NewIntent();var proof=Evidence(i);
        foreach(var invalid in new[]{proof with{Retrieved=false},proof with{AmountCents=1},proof with{Currency="USD"},proof with{Offline=true},proof with{Closed=false},proof with{MerchantId="OTHER"},proof with{ExternalId="OTHER"}})
            Assert.Throws<InvalidOperationException>(()=>i.Observe("Approved",invalid,"VERIFIED",DateTimeOffset.UtcNow));
        Assert.NotEqual(CloverPaymentStatus.Approved,i.Status);
        i.Observe("Approved",proof,"VERIFIED",DateTimeOffset.UtcNow);Assert.Equal(CloverPaymentStatus.Approved,i.Status);
    }
    [Fact] public void SaleConsumesVerifiedPaymentOnceAndAmbiguityCannotBeManuallyApproved()
    {
        var i=NewIntent();Assert.Throws<InvalidOperationException>(()=>i.ApplyToSale(Guid.NewGuid(),DateTimeOffset.UtcNow));
        i.Observe("Approved",Evidence(i),"VERIFIED",DateTimeOffset.UtcNow);var sale=Guid.NewGuid();i.ApplyToSale(sale,DateTimeOffset.UtcNow);
        i.ApplyToSale(sale,DateTimeOffset.UtcNow);Assert.Throws<InvalidOperationException>(()=>i.ApplyToSale(Guid.NewGuid(),DateTimeOffset.UtcNow));
    }
    [Fact] public void CheckoutRejectsManualCloverApprovalAndMixedIntegratedProviders()
    {
        var now=DateTimeOffset.UtcNow;var checkout=new SaleCheckout(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),100,now,now);
        var terms=new SaleCheckoutTerms(null,0,0,false,"nonFiscalTicket","finalConsumer");var id=Guid.NewGuid();
        Assert.Throws<InvalidOperationException>(()=>checkout.Prepare(0,terms,[new(id,PaymentMethod.Clover,50),new(Guid.NewGuid(),PaymentMethod.MercadoPago,50)],now));
        checkout.Prepare(0,terms,[new(id,PaymentMethod.Clover,100)],now);checkout.Commit(checkout.Revision,Guid.NewGuid(),now);
        Assert.Throws<InvalidOperationException>(()=>checkout.ApproveManual(id,null,now));
        Assert.Throws<InvalidOperationException>(()=>checkout.RejectManual(id,"Manual",now));
    }
    [Fact] public void ApprovalIsHeldAgainIfFreshReconciliationBecomesUncertain()
    {
        var i=NewIntent();i.Observe("Approved",Evidence(i),"VERIFIED",DateTimeOffset.UtcNow);
        i.Observe("NeedsReconciliation",Evidence(i),"DEVICE_UNAVAILABLE",DateTimeOffset.UtcNow);
        Assert.Equal(CloverPaymentStatus.NeedsReconciliation,i.Status);
        Assert.Throws<InvalidOperationException>(()=>i.ApplyToSale(Guid.NewGuid(),DateTimeOffset.UtcNow));
    }
    [Fact] public void OnlyFullyRejectedCheckoutCanBeDiscardedWithoutPayment()
    {
        var now=DateTimeOffset.UtcNow;var c=new SaleCheckout(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),100,now,now);
        var id=Guid.NewGuid();c.Prepare(0,new(null,0,0,false,"nonFiscalTicket","finalConsumer"),[new(id,PaymentMethod.Clover,100)],now);
        c.Commit(c.Revision,Guid.NewGuid(),now);Assert.Throws<InvalidOperationException>(()=>c.CancelUnpaid(now));
        c.LinkClover(id,Guid.NewGuid(),now);c.SyncClover(id,CloverPaymentStatus.Pending,null,now);
        Assert.Throws<InvalidOperationException>(()=>c.CancelUnpaid(now));
        c.SyncClover(id,CloverPaymentStatus.Rejected,null,now);c.CancelUnpaid(now);Assert.Equal(SaleCheckoutStatus.Canceled,c.Status);
    }

    [Fact] public void ReopeningUnpaidRetainsRejectedHistoryAndAllowsANewPlan()
    {
        var now=DateTimeOffset.UtcNow;var c=new SaleCheckout(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),100,now,now);
        var old=Guid.NewGuid();var terms=new SaleCheckoutTerms(null,0,0,false,"nonFiscalTicket","finalConsumer");
        c.Prepare(0,terms,[new(old,PaymentMethod.Clover,100)],now);c.Commit(c.Revision,Guid.NewGuid(),now);c.LinkClover(old,Guid.NewGuid(),now);
        Assert.Throws<InvalidOperationException>(()=>c.ReopenUnpaid(now));c.SyncClover(old,CloverPaymentStatus.Rejected,null,now);c.ReopenUnpaid(now);
        Assert.Equal(SaleCheckoutStatus.Prepared,c.Status);Assert.Null(c.CommitKey);c.Prepare(c.Revision,terms,[new(Guid.NewGuid(),PaymentMethod.Cash,100)],now);
        Assert.Equal(2,c.Instruments.Count);Assert.Equal(SaleCheckoutInstrumentStatus.Rejected,c.Instruments.Single(x=>x.Id==old).Status);
    }

}
