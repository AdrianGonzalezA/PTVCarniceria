using System.Text;
using System.Text.Json;
using Carnicerias.Api.Organization;
using Carnicerias.Api.Sales;
using Carnicerias.Api.Security;
using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;
namespace Carnicerias.Api.History;

public static class AdminReceiptEndpoints
{
    private static readonly JsonSerializerOptions CopyJsonOptions=new(JsonSerializerDefaults.Web);
    private static readonly string[] Kinds=["nonFiscalTicket","fiscalTicket","electronicInvoice","creditNote"];
    public static IEndpointRouteBuilder MapAdminReceiptEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group=endpoints.MapGroup("/api/admin/receipts").RequireOperationalPermission(PlatformPermissionCatalog.OrganizationManage);
        group.AddEndpointFilter(async(context,next)=>{context.HttpContext.Response.Headers.CacheControl="no-store";return await next(context);});
        group.MapGet("",ListAsync);
        group.MapGet("/sales/{id:guid}/document",(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)=>StoredReceiptBuilder.SaleAsync(accessor.Context.CompanyId,id,db,ct));
        group.MapGet("/returns/{id:guid}/document",(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)=>ReturnDocumentAsync(accessor.Context.CompanyId,id,db,ct));
        group.MapGet("/sales/{id:guid}/copy.html",(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)=>CopyAsync(id,false,false,db,accessor,ct));
        group.MapGet("/sales/{id:guid}/copy.pdf",(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)=>CopyAsync(id,false,true,db,accessor,ct));
        group.MapGet("/returns/{id:guid}/copy.html",(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)=>CopyAsync(id,true,false,db,accessor,ct));
        group.MapGet("/returns/{id:guid}/copy.pdf",(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)=>CopyAsync(id,true,true,db,accessor,ct));
        return endpoints;
    }
    private static async Task<IResult> ReturnDocumentAsync(Guid company,Guid id,PlatformAccessDbContext db,CancellationToken ct)
    {
        var fiscal=await db.SaleReturns.AsNoTracking().Where(r=>r.CompanyId==company&&r.Id==id).Select(r=>(bool?)r.FiscalRequired).SingleOrDefaultAsync(ct);
        if(fiscal is null)return Error(404,"RETURN_NOT_FOUND");
        return fiscal.Value?await StoredReceiptBuilder.CreditNoteAsync(company,null,id,db,ct):await StoredReceiptBuilder.InternalNoteAsync(company,null,id,db,ct);
    }
    private static async Task<IResult> CopyAsync(Guid id,bool note,bool pdf,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)
    {
        var company=accessor.Context.CompanyId;
        var result=note?await ReturnDocumentAsync(company,id,db,ct):await StoredReceiptBuilder.SaleAsync(company,id,db,ct);
        if(result is not IValueHttpResult {Value:{} value}||result is not IStatusCodeHttpResult {StatusCode:200})return result;
        var root=JsonSerializer.SerializeToElement(value,CopyJsonOptions);
        var html=StoredReceiptCopy.Html(root,await CompanyProfileEndpoints.BrandAsync(db,company,ct));
        return pdf?Results.File(await StoredReceiptCopy.PdfAsync(html),"application/pdf",StoredReceiptCopy.FileName(root)):Results.Content(html,"text/html",Encoding.UTF8);
    }
    private static async Task<IResult> ListAsync(PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct,string? search=null,string? kind=null,Guid? branchId=null,DateOnly? from=null,DateOnly? to=null,int page=1)
    {
        var term=search?.Trim()??"";kind=kind?.Trim();
        if(term.Length>100||!string.IsNullOrEmpty(kind)&&!Kinds.Contains(kind)||page is <1 or >100000||branchId==Guid.Empty||from>to||to==DateOnly.MaxValue||from is {} first&&to is {} last&&last.DayNumber-first.DayNumber>366)return Error(400,"VALIDATION_ERROR");
        var company=accessor.Context.CompanyId;
        if(branchId.HasValue&&!await db.Branches.AsNoTracking().AnyAsync(b=>b.CompanyId==company&&b.Id==branchId,ct))return Error(404,"BRANCH_NOT_FOUND");
        var originalDocuments=db.FiscalDocuments.AsNoTracking().Where(d=>d.CompanyId==company&&d.SaleReturnId==null&&d.Status==FiscalDocumentStatus.Authorized);
        var sales=from sale in db.ConfirmedSales.AsNoTracking()
            where sale.CompanyId==company
            join document in originalDocuments on sale.Id equals document.SaleId into documents
            from document in documents.DefaultIfEmpty()
            select new Row
            {
                Id=document==null?sale.Id:document.Id,SourceId=sale.Id,SaleId=sale.Id,Kind=sale.DocumentType==SaleDocumentType.NonFiscalTicket?"nonFiscalTicket":sale.DocumentType==SaleDocumentType.FiscalTicket?"fiscalTicket":"electronicInvoice",
                Date=document==null?sale.ConfirmedAtUtc:document.AuthorizedAtUtc??document.CreatedAtUtc,BranchId=sale.BranchId,
                BranchName=db.Branches.Where(b=>b.CompanyId==company&&b.Id==sale.BranchId).Select(b=>b.Name).FirstOrDefault()??"Sucursal",
                Customer=sale.RecipientName??sale.CustomerName??"Consumidor final",Document=sale.RecipientDocumentNumber??"",Total=sale.Total,PointOfSale=document==null?null:document.PointOfSale,Number=document==null?null:document.Number,VoucherType=document==null?null:document.VoucherType,ReturnNumber=null,
                CanReprint=sale.DocumentType==SaleDocumentType.NonFiscalTicket||document!=null&&document.Snapshot!=null&&document.Snapshot.Total==document.Total&&document.Cae!=null&&document.CaeExpiry!=null&&document.Total==sale.Total&&document.IssuerName!=null&&document.IssuerAddress!=null&&(document.VoucherType==1||document.VoucherType==6),
                Status=sale.DocumentType==SaleDocumentType.NonFiscalTicket?"ready":document==null?"notAuthorized":document.Snapshot==null||document.IssuerName==null||document.IssuerAddress==null?"incomplete":"authorized"
            };
        var notes=from document in db.FiscalDocuments.AsNoTracking()
            join returned in db.SaleReturns.AsNoTracking() on document.SaleReturnId equals (Guid?)returned.Id
            join sale in db.ConfirmedSales.AsNoTracking() on returned.SaleId equals sale.Id
            where document.CompanyId==company&&returned.CompanyId==company&&sale.CompanyId==company&&document.SaleId==sale.Id&&document.Status==FiscalDocumentStatus.Authorized
            select new Row
            {
                Id=document.Id,SourceId=returned.Id,SaleId=sale.Id,Kind="creditNote",Date=document.AuthorizedAtUtc??document.CreatedAtUtc,BranchId=returned.BranchId,
                BranchName=db.Branches.Where(b=>b.CompanyId==company&&b.Id==returned.BranchId).Select(b=>b.Name).FirstOrDefault()??"Sucursal",
                Customer=sale.RecipientName??sale.CustomerName??"Consumidor final",Document=sale.RecipientDocumentNumber??"",Total=document.Total,PointOfSale=document.PointOfSale,Number=document.Number,VoucherType=document.VoucherType,ReturnNumber=returned.Number,
                CanReprint=document.Snapshot!=null&&document.Snapshot.Total==document.Total&&document.Total==returned.Total&&document.Cae!=null&&document.CaeExpiry!=null&&document.IssuerName!=null&&document.IssuerAddress!=null&&(document.VoucherType==3||document.VoucherType==8),Status=document.Snapshot!=null&&document.IssuerName!=null&&document.IssuerAddress!=null&&(document.VoucherType==3||document.VoucherType==8)?"authorized":"incomplete"
            };
        var internalNotes=from returned in db.SaleReturns.AsNoTracking()
            join sale in db.ConfirmedSales.AsNoTracking() on returned.SaleId equals sale.Id
            where returned.CompanyId==company&&sale.CompanyId==company&&sale.BranchId==returned.BranchId&&
                !returned.FiscalRequired&&sale.DocumentType==SaleDocumentType.NonFiscalTicket&&returned.CompletedAtUtc!=null&&returned.CanceledAtUtc==null
            select new Row
            {
                Id=returned.Id,SourceId=returned.Id,SaleId=sale.Id,Kind="creditNote",Date=returned.CompletedAtUtc!.Value,BranchId=returned.BranchId,
                BranchName=db.Branches.Where(b=>b.CompanyId==company&&b.Id==returned.BranchId).Select(b=>b.Name).FirstOrDefault()??"Sucursal",
                Customer=sale.RecipientName??sale.CustomerName??"Consumidor final",Document=sale.RecipientDocumentNumber??"",Total=returned.Total,
                PointOfSale=null,Number=null,VoucherType=null,ReturnNumber=returned.Number,CanReprint=true,Status="internalNote"
            };
        IQueryable<Row> query=sales.Concat(notes).Concat(internalNotes);
        if(branchId.HasValue)query=query.Where(r=>r.BranchId==branchId);
        if(!string.IsNullOrEmpty(kind))query=query.Where(r=>r.Kind==kind);
        if(from is {} start){var utc=new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(-3)).ToUniversalTime();query=query.Where(r=>r.Date>=utc);}
        if(to is {} end){var utc=new DateTimeOffset(end.AddDays(1).ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(-3)).ToUniversalTime();query=query.Where(r=>r.Date<utc);}
        if(term.Length>0)
        {
            var pattern="%"+term.Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_")+"%";
            var parts=term.Split('-');long number=0;int point=0;var numbered=parts.Length==1?long.TryParse(parts[0],out number):parts.Length==2&&int.TryParse(parts[0],out point)&&long.TryParse(parts[1],out number);
            var returnText=term.StartsWith("Devolución",StringComparison.OrdinalIgnoreCase)||term.StartsWith("Devolucion",StringComparison.OrdinalIgnoreCase)?term[10..].Trim():term.StartsWith("DEV",StringComparison.OrdinalIgnoreCase)?term[3..].Trim():"";
            var dev=long.TryParse(returnText,out var parsedDev)?parsedDev:0;
            var digits=term.All(c=>char.IsAsciiDigit(c)||c is '-' or ' ' or '.')?string.Concat(term.Where(char.IsAsciiDigit)):"";
            query=query.Where(r=>EF.Functions.ILike(r.Customer,pattern)||EF.Functions.ILike(r.Document,pattern)||digits.Length>0&&EF.Functions.ILike(r.Document.Replace("-","").Replace(" ","").Replace(".",""),"%"+digits+"%")||EF.Functions.ILike(r.SaleId.ToString(),pattern)||EF.Functions.ILike(r.SourceId.ToString(),pattern)||numbered&&r.Number==number&&(point==0||r.PointOfSale==point)||dev>0&&r.ReturnNumber==dev );
        }
        var totalItems=await query.LongCountAsync(ct);
        var items=await query.OrderByDescending(r=>r.Date).ThenBy(r=>r.Id).Skip((page-1)*30).Take(30).ToArrayAsync(ct);
        return Results.Ok(new{items,page,pageSize=30,totalItems});
    }
    private sealed class Row
    {
        public Guid Id{get;init;} public Guid SourceId{get;init;} public Guid SaleId{get;init;} public string Kind{get;init;}="";public DateTimeOffset Date{get;init;}public Guid BranchId{get;init;}public string BranchName{get;init;}="";public string Customer{get;init;}="";public string Document{get;init;}="";public decimal Total{get;init;}public int? PointOfSale{get;init;}public long? Number{get;init;}public int? VoucherType{get;init;}public long? ReturnNumber{get;init;}public bool CanReprint{get;init;}public string Status{get;init;}="";
    }
    private static IResult Error(int status,string code)=>Results.Json(new{error=new{code,message="No se pudieron consultar los comprobantes"}},statusCode:status);
}
