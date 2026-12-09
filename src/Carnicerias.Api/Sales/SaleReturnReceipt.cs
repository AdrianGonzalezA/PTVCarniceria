using Carnicerias.Api.Security;
using Carnicerias.Infrastructure;
namespace Carnicerias.Api.Sales;

public static partial class SaleReturnEndpoints
{
    private static Task<IResult> CreditNoteReceiptAsync(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)
        =>StoredReceiptBuilder.CreditNoteAsync(accessor.Context.CompanyId,accessor.Context.BranchId,id,db,ct);
}
