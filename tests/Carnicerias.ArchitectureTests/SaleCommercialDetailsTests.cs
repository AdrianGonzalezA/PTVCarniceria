using Carnicerias.Infrastructure;

namespace Carnicerias.ArchitectureTests;

public sealed class SaleCommercialDetailsTests
{
    [Fact]
    public void InvoiceRecipientAndAccountDebtorRemainIndependent()
    {
        var company=Guid.NewGuid();var branch=Guid.NewGuid();var cashier=Guid.NewGuid();var shift=Guid.NewGuid();
        var juan=Guid.NewGuid();var pedro=Guid.NewGuid();var now=DateTimeOffset.UtcNow;
        var document=SaleDocumentChoice.Create("electronicInvoice","finalConsumer","Juan",null,null,2500m);
        var sale=new ConfirmedSale(company,branch,cashier,shift,Guid.NewGuid(),Guid.NewGuid(),2500m,"hash",now,
            customerId:pedro,accountChargeAmount:2500m,customerCode:"PEDRO",customerName:"Pedro",
            documentChoice:document,fiscalCustomerId:juan,fiscalCustomerCode:"JUAN");
        var charge=new CustomerSaleCharge(company,branch,pedro,sale.Id,cashier,shift,2500m,now);
        Assert.Equal(juan,sale.FiscalCustomerId);Assert.Equal("Juan",sale.RecipientName);
        Assert.Equal(pedro,sale.CustomerId);Assert.Equal("Pedro",sale.CustomerName);
        Assert.Equal(pedro,charge.CustomerId);Assert.Equal(sale.Id,charge.SaleId);Assert.Equal(2500m,charge.Amount);
    }

    [Fact]
    public void FiscalRecipientKeepsLocalityAndProvince()
    {
        var choice = SaleDocumentChoice.Create("electronicInvoice", "registered",
            "Cliente SA", "30000000007", "Calle 123", 100m,
            "Córdoba", "Córdoba");

        Assert.Equal("Córdoba", choice.RecipientLocality);
        Assert.Equal("Córdoba", choice.RecipientProvince);
    }

    [Fact]
    public void ConfirmedSaleKeepsOptionalOrderAndFiscalCustomerSnapshot()
    {
        var companyId = Guid.NewGuid();
        var choice = SaleDocumentChoice.Create("electronicInvoice", "registered",
            "Cliente SA", "30000000007", "Calle 123", 100m,
            "Córdoba", "Córdoba");
        var sale = new ConfirmedSale(companyId, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100m, "hash",
            DateTimeOffset.UtcNow, documentChoice: choice, fiscalCustomerId: Guid.NewGuid(),
            fiscalCustomerCode: "CLI-1", purchaseOrderNumber: "OC-42");

        Assert.Equal("CLI-1", sale.FiscalCustomerCode);
        Assert.Equal("OC-42", sale.PurchaseOrderNumber);
        Assert.Equal("Córdoba", sale.RecipientLocality);
    }
}
