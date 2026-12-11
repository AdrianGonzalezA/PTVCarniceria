using System.Text;
using System.Text.Json;
using Carnicerias.Api.History;
using Carnicerias.Api.Organization;
using Carnicerias.Api.Security;
using Carnicerias.Infrastructure;
namespace Carnicerias.Api.Sales;

public static partial class SaleReturnEndpoints
{
    private static readonly JsonSerializerOptions InternalNoteJsonOptions=new(JsonSerializerDefaults.Web);
    private static Task<IResult> CreditNoteReceiptAsync(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)
        =>StoredReceiptBuilder.CreditNoteAsync(accessor.Context.CompanyId,accessor.Context.BranchId,id,db,ct);
    private static Task<IResult> InternalNoteReceiptAsync(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)
        =>StoredReceiptBuilder.InternalNoteAsync(accessor.Context.CompanyId,accessor.Context.BranchId,id,db,ct);
    private static async Task<IResult> InternalNoteCopyAsync(Guid id,bool pdf,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)
    {
        var result=await InternalNoteReceiptAsync(id,db,accessor,ct);
        if(result is not IValueHttpResult {Value:{} value}||result is not IStatusCodeHttpResult {StatusCode:200})return result;
        var root=JsonSerializer.SerializeToElement(value,InternalNoteJsonOptions);
        var html=StoredReceiptCopy.Html(root,await CompanyProfileEndpoints.BrandAsync(db,accessor.Context.CompanyId,ct));
        return pdf?Results.File(await StoredReceiptCopy.PdfAsync(html),"application/pdf",StoredReceiptCopy.FileName(root)):Results.Content(html,"text/html",Encoding.UTF8);
    }
}
