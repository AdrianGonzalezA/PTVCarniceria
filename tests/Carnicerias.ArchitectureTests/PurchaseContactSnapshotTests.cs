using Carnicerias.Infrastructure;
namespace Carnicerias.ArchitectureTests;
public sealed class PurchaseContactSnapshotTests
{
 [Fact]public void ConsumerEmailCopyRequiresOnlyEmailBelowIdentificationThreshold(){var choice=SaleDocumentChoice.Create("electronicInvoice","finalConsumer",null,null,null,1200,recipientEmail:" comprador@example.com ",emailCopyRequested:true);Assert.Equal("comprador@example.com",choice.RecipientEmail);Assert.True(choice.EmailCopyRequested);Assert.Null(choice.RecipientName);Assert.Null(choice.RecipientAddress);Assert.Throws<ArgumentException>(()=>SaleDocumentChoice.Create("electronicInvoice","finalConsumer",null,null,null,1200,emailCopyRequested:true));}
 [Fact]public void ContactAlsoSurvivesOnANonFiscalPurchaseTicket(){var choice=SaleDocumentChoice.Create("nonFiscalTicket","finalConsumer",null,null,null,1200,recipientEmail:"cliente@example.com",recipientPhone:"3511234567",emailCopyRequested:true);Assert.Equal("cliente@example.com",choice.RecipientEmail);Assert.Equal("3511234567",choice.RecipientPhone);}
 [Fact]public void ExplicitCuilIsPreservedAndDoesNotBypassFiscalRequirements(){var choice=SaleDocumentChoice.Create("electronicInvoice","finalConsumer",null,"20164755100",null,10000000,recipientDocumentType:"CUIL");Assert.Equal("CUIL",choice.RecipientDocumentType);Assert.Throws<ArgumentException>(()=>SaleDocumentChoice.Create("electronicInvoice","registered","Cliente","20164755100","Domicilio",1200,recipientDocumentType:"CUIL"));}
}
