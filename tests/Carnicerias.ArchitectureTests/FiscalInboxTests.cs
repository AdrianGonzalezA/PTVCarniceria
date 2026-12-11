using Carnicerias.Api.Fiscal;
using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;

namespace Carnicerias.ArchitectureTests;

public sealed class FiscalInboxTests
{
    [Fact]
    public void InboxOnlyContainsSalesOfTheCurrentCompanyBranchCashierAndTerminal()
    {
        var company = Guid.NewGuid(); var branch = Guid.NewGuid();
        var cashier = Guid.NewGuid(); var terminal = Guid.NewGuid();
        ConfirmedSale Sale(Guid c, Guid b, Guid u, Guid t) => new(c, b, u,
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100m, new string('a', 64),
            DateTimeOffset.UtcNow, posTerminalId: t,
            documentChoice: SaleDocumentChoice.Create("electronicInvoice", "finalConsumer", null, null, null, 100m));
        var own = Sale(company, branch, cashier, terminal);
        var nonFiscal = new ConfirmedSale(company, branch, cashier, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100m, new string('a',64), DateTimeOffset.UtcNow, posTerminalId: terminal);
        var rows = new[] { own, nonFiscal, Sale(Guid.NewGuid(),branch,cashier,terminal),
            Sale(company,Guid.NewGuid(),cashier,terminal), Sale(company,branch,Guid.NewGuid(),terminal),
            Sale(company,branch,cashier,Guid.NewGuid()) }.AsQueryable();
        Assert.Equal(own.Id, Assert.Single(FiscalInboxEndpoints.ForScope(rows, company, branch, cashier, terminal)).Id);
    }
    [Fact]
    public void HidesOnlyTheSelectedHistoricalSalesAndKeepsNewSalesVisible()
    {
        var company=Guid.NewGuid();var branch=Guid.NewGuid();var cashier=Guid.NewGuid();var terminal=Guid.NewGuid();
        ConfirmedSale Sale()=>new(company,branch,cashier,Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),100m,new string('a',64),DateTimeOffset.UtcNow,posTerminalId:terminal);
        var old=Sale();var fresh=Sale();var rows=new[]{old,fresh}.AsQueryable();
        var visible=FiscalInboxEndpoints.ForNotifications(rows,[old.Id]);
        Assert.Equal(fresh.Id,Assert.Single(visible).Id);
        Assert.Equal(2,FiscalInboxEndpoints.ForNotifications(rows,[]).Count());
    }

}
