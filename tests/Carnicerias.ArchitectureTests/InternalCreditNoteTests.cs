using System.Text.Json;
using Carnicerias.Api.History;
using Carnicerias.Api.Sales;
using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
namespace Carnicerias.ArchitectureTests;
public sealed class InternalCreditNoteTests
{
    [Fact]
    public void InternalNoteUsesTicketLayoutAndNeverIncludesFiscalAuthorization()
    {
        var payload=JsonSerializer.SerializeToElement(new {
            branch="Alta Córdoba",terminal="Caja 1",cashier="demo",fiscal=(object?)null,
            internalNote=new{returnId=Guid.NewGuid(),number=53,reason="Devolución <prueba> Pagos y saldo a cuenta"},
            sale=new {documentType="nonFiscalTicket",confirmedAtUtc="2026-12-11T13:37:00Z",total=100m,
                accountChargeAmount=0m,creditAppliedAmount=0m,changeAmount=0m,
                lines=new[]{new{code="50052",name="Agua",unit="un",quantity=1m,unitPrice=100m,lineTotal=100m}},
                payments=new[]{new{method="cash",appliedAmount=100m}}}});
        var html=StoredReceiptCopy.Html(payload,null);
        Assert.Contains("NOTA DE CRÉDITO NO FISCAL",html);
        Assert.Contains("53",html);Assert.Contains("Devoluci",html);Assert.Contains("&lt;prueba&gt;",html);
        Assert.Contains("Pagos y saldo a cuenta",html);
        Assert.Contains("receipt-format",html);Assert.DoesNotContain("CAE ",html);
        Assert.DoesNotContain("Codigo ",html);
    }
    [Fact]
    public void OnlyCompletedNonFiscalReturnsOfTheOriginalSaleCanProduceInternalNotes()
    {
        var company=Guid.NewGuid();var branch=Guid.NewGuid();var cashier=Guid.NewGuid();var terminal=Guid.NewGuid();
        var sale=new ConfirmedSale(company,branch,cashier,Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),100m,new string('a',64),DateTimeOffset.UtcNow,posTerminalId:terminal);
        SaleReturn Returned(bool fiscal=false)=>new(company,branch,sale.Id,cashier,Guid.NewGuid(),terminal,
            Guid.NewGuid(),new string('b',64),"Devolución de prueba",fiscal,
            [new SaleReturnLine(new ReturnLineAmounts(Guid.NewGuid(),1m,false,100m,0m,0m,null,null))],[],100m,DateTimeOffset.UtcNow);
        var pending=Returned();Assert.False(StoredReceiptBuilder.CanPrintInternalNote(pending,sale));
        pending.Complete(DateTimeOffset.UtcNow);Assert.True(StoredReceiptBuilder.CanPrintInternalNote(pending,sale));
        var canceled=Returned();canceled.Cancel(DateTimeOffset.UtcNow);Assert.False(StoredReceiptBuilder.CanPrintInternalNote(canceled,sale));
        var fiscal=Returned(true);fiscal.AuthorizeCreditNote(Guid.NewGuid());fiscal.Complete(DateTimeOffset.UtcNow);
        Assert.False(StoredReceiptBuilder.CanPrintInternalNote(fiscal,sale));
        var other=new ConfirmedSale(company,branch,cashier,Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),100m,new string('c',64),DateTimeOffset.UtcNow,posTerminalId:terminal);
        Assert.False(StoredReceiptBuilder.CanPrintInternalNote(pending,other));
    }
}
