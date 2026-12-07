using Carnicerias.Api.Customers;
using Carnicerias.Api.Fiscal;
using Carnicerias.Infrastructure;
namespace Carnicerias.ArchitectureTests;
public sealed class CustomerRegistryUpdateTests
{
 [Fact] public void NewRegistryDataReplacesOldFiscalDataButPreservesContactAndIdentity(){var c=new CustomerAccount(Guid.NewGuid(),"C-1","Nombre viejo");var id=c.Id;c.UpdateContact("cliente@example.com","3511234567");c.UpdateFiscalProfile(SaleRecipientTaxStatus.Registered,"20164755100","Domicilio viejo","Córdoba","Córdoba");Assert.True(CustomerRegistryUpdater.Apply(c,new ArcaRegistryPerson("20164755100","ANA GARCIA","SAN MANUEL 9","SAN MANUEL","BUENOS AIRES","smallTaxpayer"),DateTimeOffset.UtcNow));Assert.Equal(id,c.Id);Assert.Equal("C-1",c.Code);Assert.Equal("ANA GARCIA",c.Name);Assert.Equal("SAN MANUEL 9",c.FiscalAddress);Assert.Equal(SaleRecipientTaxStatus.SmallTaxpayer,c.FiscalTaxStatus);Assert.Equal("cliente@example.com",c.Email);Assert.False(c.CreditEnabled);}
 [Fact] public void MissingOrAmbiguousRegistryDataDoesNotClearVerifiedValues(){var c=new CustomerAccount(Guid.NewGuid(),"C-1","Nombre");c.UpdateFiscalProfile(SaleRecipientTaxStatus.Registered,"20164755100","Domicilio","Córdoba","Córdoba");Assert.False(CustomerRegistryUpdater.Apply(c,new ArcaRegistryPerson("20164755100",null,null,null,null,null),DateTimeOffset.UtcNow));Assert.Equal("Nombre",c.Name);Assert.Equal("Domicilio",c.FiscalAddress);Assert.Equal(SaleRecipientTaxStatus.Registered,c.FiscalTaxStatus);}
}
