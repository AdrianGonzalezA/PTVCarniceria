using Carnicerias.Infrastructure;
using Carnicerias.Domain.Sales;
namespace Carnicerias.ArchitectureTests;
public sealed class SaleReturnTests
{
    private static SaleReturn Create(bool fiscal=false)
    {
        var line=new SaleReturnLine(new ReturnLineAmounts(Guid.NewGuid(),1,false,100,0,0,null,null));
        var payment=new SaleReturnRefund(Guid.NewGuid(),PaymentMethod.Cash,100);
        return new(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),"hash","Devolución de prueba",fiscal,[line],[payment],0,DateTimeOffset.UtcNow);
    }
    [Fact] public void CompletionRequiresFiscalAndPaymentConfirmation()
    {
        var r=Create(true);Assert.Throws<InvalidOperationException>(()=>r.Complete(DateTimeOffset.UtcNow));
        r.AuthorizeCreditNote(Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(()=>r.Complete(DateTimeOffset.UtcNow));
        r.Refunds[0].Confirm("Entrega de efectivo",DateTimeOffset.UtcNow);
        r.Complete(DateTimeOffset.UtcNow);Assert.NotNull(r.CompletedAtUtc);
        Assert.Throws<InvalidOperationException>(()=>r.Cancel(DateTimeOffset.UtcNow));
    }
    [Fact] public void CancelReleasesOnlyAnUnprocessedRequest()
    {
        var r=Create();r.Cancel(DateTimeOffset.UtcNow);Assert.NotNull(r.CanceledAtUtc);
        Assert.Throws<InvalidOperationException>(()=>r.Complete(DateTimeOffset.UtcNow));
        var other=Create();other.Refunds[0].Confirm("Entregado",DateTimeOffset.UtcNow);
        Assert.Throws<InvalidOperationException>(()=>other.Cancel(DateTimeOffset.UtcNow));
    }
    [Fact] public void AConfirmedRefundCannotChangeOrBeRepeated()
    {
        var r=Create().Refunds[0];r.Confirm("Referencia comprobada",DateTimeOffset.UtcNow);
        Assert.Equal(SaleReturnRefundStatus.Completed,r.Status);
        Assert.Throws<InvalidOperationException>(()=>r.Confirm("Otra",DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(()=>new SaleReturnRefund(Guid.NewGuid(),PaymentMethod.Cash,0));
    }
    [Fact] public void FailedProviderRefundKeepsEvidenceWithoutBecomingMoneyOrRestartingAnAttempt()
    {
        var refund=new SaleReturnRefund(Guid.NewGuid(),PaymentMethod.MercadoPago,25);refund.BeginProcessing();refund.RecordProviderRefund("REFFAILED");refund.MarkFailed();
        Assert.Equal(SaleReturnRefundStatus.Failed,refund.Status);Assert.Null(refund.ConfirmedAtUtc);Assert.Equal("REFFAILED",refund.ProviderRefundId);
        Assert.Throws<InvalidOperationException>(()=>refund.BeginProcessing());Assert.Throws<InvalidOperationException>(()=>refund.Confirm("Incorrect confirmation",DateTimeOffset.UtcNow));
    }
}
