using Carnicerias.Api.Fiscal;
using Carnicerias.Infrastructure;
namespace Carnicerias.Api.Customers;

public static class CustomerRegistryUpdater
{
    public static bool Apply(CustomerAccount customer,ArcaRegistryPerson person,DateTimeOffset at)
    {
        var status=person.TaxStatus switch {"registered"=>SaleRecipientTaxStatus.Registered,
            "smallTaxpayer"=>SaleRecipientTaxStatus.SmallTaxpayer,"exempt"=>SaleRecipientTaxStatus.Exempt,
            "finalConsumer"=>SaleRecipientTaxStatus.FinalConsumer,_=>(SaleRecipientTaxStatus?)null};
        if(status is null || customer.FiscalDocumentNumber is {Length:>0} existing && existing!=person.Cuit)return false;
        var name=string.IsNullOrWhiteSpace(person.Name)?customer.Name:person.Name;
        var address=string.IsNullOrWhiteSpace(person.Address)?customer.FiscalAddress:person.Address;
        var locality=string.IsNullOrWhiteSpace(person.Locality)?customer.FiscalLocality:person.Locality;
        var province=string.IsNullOrWhiteSpace(person.Province)?customer.FiscalProvince:person.Province;
        var postal=string.IsNullOrWhiteSpace(person.PostalCode)?customer.FiscalPostalCode:person.PostalCode;
        try{
            var validated=new CustomerAccount(customer.CompanyId,customer.Code,name);
            validated.UpdateFiscalProfile(status,person.Cuit,address,locality,province);
            validated.UpdateFiscalIdentity(person.DocumentType??customer.FiscalDocumentType??"CUIT",postal);
            if(person.RegistryDataJson is not null)validated.RecordArcaData(person.RegistryDataJson,at);
            customer.UpdateDetails(customer.Code,name);
            customer.UpdateFiscalProfile(status,person.Cuit,address,locality,province);
            customer.UpdateFiscalIdentity(validated.FiscalDocumentType,postal);
            if(person.RegistryDataJson is not null)customer.RecordArcaData(person.RegistryDataJson,at);
            return true;
        }catch(ArgumentException){return false;}
    }
}
