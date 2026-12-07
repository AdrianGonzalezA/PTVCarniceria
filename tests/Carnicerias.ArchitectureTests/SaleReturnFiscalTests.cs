using Carnicerias.Api.Fiscal;
using Carnicerias.Infrastructure;
namespace Carnicerias.ArchitectureTests;
public sealed class SaleReturnFiscalTests
{
    [Fact] public void CreditNoteRequiresAnAssociatedOriginalOfTheSameClass()
    {
        var association=new ArcaAssociatedVoucher(6,99,29,"30710106513",new DateOnly(2026,12,7));
        var request=new ArcaCaeRequest(99,8,1,new DateOnly(2026,12,7),99,0,5,121m,100m,0,0,[new ArcaVatAmount(5,100m,21m)],association);
        Assert.Equal(association,request.AssociatedVoucher);
        Assert.Throws<ArgumentException>(()=>new ArcaCaeRequest(99,8,1,new DateOnly(2026,12,7),99,0,5,121m,100m,0,0,[new ArcaVatAmount(5,100m,21m)]));
        Assert.Throws<ArgumentException>(()=>new ArcaCaeRequest(99,3,1,new DateOnly(2026,12,7),99,0,5,121m,100m,0,0,[new ArcaVatAmount(5,100m,21m)],association));
    }
    [Fact] public void FiscalDocumentKeepsReturnIdentityAndDoesNotChangeInvoiceTypes()
    {
        var id=Guid.NewGuid();var document=new FiscalDocument(Guid.NewGuid(),Guid.NewGuid(),"30710106513",99,8,1,new DateOnly(2026,12,7),121,99,0,DateTimeOffset.UtcNow,saleReturnId:id);
        Assert.Equal(id,document.SaleReturnId);
        Assert.Throws<ArgumentException>(()=>new FiscalDocument(Guid.NewGuid(),Guid.NewGuid(),"30710106513",99,8,1,new DateOnly(2026,12,7),121,99,0,DateTimeOffset.UtcNow));
    }
}
