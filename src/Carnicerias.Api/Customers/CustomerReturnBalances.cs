using Carnicerias.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace Carnicerias.Api.Customers;

public sealed record EffectiveCustomerSaleCharge
{
    public Guid Id {get;init;} public Guid CompanyId {get;init;} public Guid BranchId {get;init;} public Guid CustomerId {get;init;}
    public Guid SaleId {get;init;} public Guid CashierId {get;init;} public Guid CashierShiftId {get;init;}
    public decimal OriginalAmount {get;init;} public decimal Amount {get;init;} public DateTimeOffset CreatedAtUtc {get;init;}
}
public static class CustomerReturnBalances
{
    public static IQueryable<EffectiveCustomerSaleCharge> EffectiveCustomerSaleCharges(this PlatformAccessDbContext db)
        =>db.CustomerSaleCharges.AsNoTracking().Select(c=>new EffectiveCustomerSaleCharge {Id=c.Id,CompanyId=c.CompanyId,BranchId=c.BranchId,CustomerId=c.CustomerId,
            SaleId=c.SaleId,CashierId=c.CashierId,CashierShiftId=c.CashierShiftId,
            OriginalAmount=c.Amount,Amount=c.Amount-(db.CustomerSaleReturnCredits.Where(r=>r.CompanyId==c.CompanyId&&r.SaleId==c.SaleId).Sum(r=>(decimal?)r.DebtReduction)??0),CreatedAtUtc=c.CreatedAtUtc});
    public static Task<decimal> ReturnCreditAsync(this PlatformAccessDbContext db,Guid companyId,Guid customerId,CancellationToken ct)
        =>db.CustomerSaleReturnCredits.Where(r=>r.CompanyId==companyId&&r.CustomerId==customerId).SumAsync(r=>r.CreditIncrease,ct);
}
