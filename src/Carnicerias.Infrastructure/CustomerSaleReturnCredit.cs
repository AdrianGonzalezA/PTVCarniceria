namespace Carnicerias.Infrastructure;

/// <summary>A return reduces outstanding debt first; any paid portion becomes customer credit without cash movement.</summary>
public sealed class CustomerSaleReturnCredit
{
    private CustomerSaleReturnCredit() { }
    public CustomerSaleReturnCredit(Guid companyId,Guid customerId,Guid saleId,Guid saleReturnId,
        decimal debtReduction,decimal creditIncrease,DateTimeOffset now)
    {
        if(new[]{companyId,customerId,saleId,saleReturnId}.Any(x=>x==Guid.Empty)||debtReduction<0||creditIncrease<0||
            debtReduction+creditIncrease<=0||decimal.Round(debtReduction,2)!=debtReduction||decimal.Round(creditIncrease,2)!=creditIncrease)
            throw new ArgumentException("RETURN_ACCOUNT_INVALID");
        CompanyId=companyId;CustomerId=customerId;SaleId=saleId;SaleReturnId=saleReturnId;
        DebtReduction=debtReduction;CreditIncrease=creditIncrease;CreatedAtUtc=now.ToUniversalTime();
    }
    public Guid SaleReturnId {get;private set;}
    public Guid CompanyId {get;private set;}
    public Guid CustomerId {get;private set;}
    public Guid SaleId {get;private set;}
    public decimal DebtReduction {get;private set;}
    public decimal CreditIncrease {get;private set;}
    public DateTimeOffset CreatedAtUtc {get;private set;}
}
