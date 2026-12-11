using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Carnicerias.Api.Security;
using Carnicerias.Api.Fiscal;
using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace Carnicerias.Api.Sales;

public static partial class SaleReturnEndpoints
{
    public static IEndpointRouteBuilder MapSaleReturnEndpoints(this IEndpointRouteBuilder app)
    {
        var group=app.MapGroup("/api/pos/returns").RequireOperationalPermission(PlatformPermissionCatalog.PosSalesReturn);
        group.AddEndpointFilter(async(context,next)=>
        {
            context.HttpContext.Response.Headers.CacheControl="no-store";
            var http=context.HttpContext;
            if(!HttpMethods.IsGet(http.Request.Method)&&http.Request.Headers.Origin.ToString() is {Length:>0} origin&&!RequestOriginValidator.IsAllowed(origin,http.Request))return Error(403,"CSRF_REJECTED");
            try{return await next(context);}
            catch(ArgumentException e)when(e.Message.StartsWith("RETURN_",StringComparison.Ordinal)){return Error(400,e.Message);}
            catch(InvalidOperationException e)when(e.Message.StartsWith("RETURN_",StringComparison.Ordinal)){return Error(409,e.Message);}
            catch(DbUpdateException e)when(e.InnerException is PostgresException {SqlState:"23505" or "40001" or "40P01"}){return Error(409,"RETURN_CHANGED_RELOAD");}
            catch(PostgresException e)when(e.SqlState is "40001" or "40P01"){return Error(409,"RETURN_CHANGED_RELOAD");}
            catch(InvalidOperationException e)when(e.InnerException is DbUpdateException {InnerException:PostgresException {SqlState:"40001" or "40P01"}}){return Error(409,"RETURN_CHANGED_RELOAD");}
        });
        group.MapGet("/sales",SearchSalesAsync);group.MapGet("/sales/{saleId:guid}",SaleAsync);
        group.MapGet("",ListAsync);group.MapGet("/{id:guid}",GetAsync);
        group.MapGet("/{id:guid}/credit-note-receipt",CreditNoteReceiptAsync);
        group.MapGet("/{id:guid}/internal-note-receipt",InternalNoteReceiptAsync);
        group.MapGet("/{id:guid}/internal-note-copy.html",(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)=>InternalNoteCopyAsync(id,false,db,accessor,ct));
        group.MapGet("/{id:guid}/internal-note-copy.pdf",(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)=>InternalNoteCopyAsync(id,true,db,accessor,ct));
        group.MapPost("/preview",PreviewAsync);group.MapPost("",CreateAsync);
        group.MapPost("/{id:guid}/credit-note",IssueCreditNoteAsync);group.MapPost("/{id:guid}/refunds/{refundId:guid}",RefundAsync);
        group.MapPost("/{id:guid}/complete",CompleteAsync);group.MapPost("/{id:guid}/cancel",CancelAsync);
        return app;
    }
    private static async Task<IResult> SearchSalesAsync(PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct,
        string? search=null,DateOnly? from=null,DateOnly? to=null)
    {
        var term=search?.Trim()??"";if(term.Length>100||from>to||from is {} first&&to is {} last&&last.DayNumber-first.DayNumber>366)return Error(400,"RETURN_SEARCH_INVALID");
        var query=db.ConfirmedSales.AsNoTracking().Where(s=>s.CompanyId==accessor.Context.CompanyId&&s.BranchId==accessor.Context.BranchId);
        if(from is {} start){var utc=new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(-3)).ToUniversalTime();query=query.Where(s=>s.ConfirmedAtUtc>=utc);}
        if(to is {} end){var utc=new DateTimeOffset(end.AddDays(1).ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(-3)).ToUniversalTime();query=query.Where(s=>s.ConfirmedAtUtc<utc);}
        if(term.Length>0)
        {
            var pattern="%"+term.Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_")+"%";
            var numbered=term.Split('-');var point=numbered.Length==2&&int.TryParse(numbered[0],out var p)?p:0;
            var number=long.TryParse(numbered[^1],out var n)?n:-1;
            query=query.Where(s=>EF.Functions.ILike(s.Id.ToString(),pattern)||EF.Functions.ILike(s.RecipientName??s.CustomerName??"",pattern)||
                EF.Functions.ILike(s.RecipientDocumentNumber??"",pattern)||db.FiscalDocuments.Any(d=>d.CompanyId==s.CompanyId&&d.SaleId==s.Id&&d.SaleReturnId==null&&d.Status==FiscalDocumentStatus.Authorized&&d.Number==number&&(point==0||d.PointOfSale==point)));
        }
        var sales=await query.OrderByDescending(s=>s.ConfirmedAtUtc).ThenBy(s=>s.Id).Take(30).ToArrayAsync(ct);
        var ids=sales.Select(s=>s.Id).ToArray();var documents=await db.FiscalDocuments.AsNoTracking().Where(d=>ids.Contains(d.SaleId)&&d.CompanyId==accessor.Context.CompanyId&&d.SaleReturnId==null&&d.Status==FiscalDocumentStatus.Authorized).ToDictionaryAsync(d=>d.SaleId,ct);
        return Results.Ok(sales.Select(s=>new{s.Id,date=s.ConfirmedAtUtc,s.Total,customer=s.RecipientName??s.CustomerName??"Consumidor final",document=s.RecipientDocumentNumber,receipt=documents.TryGetValue(s.Id,out var d)?$"{d.PointOfSale:D5}-{d.Number:D8}":s.DocumentType==SaleDocumentType.NonFiscalTicket?"Ticket sin numeración fiscal":"Venta sin autorización fiscal",fiscal=s.DocumentType!=SaleDocumentType.NonFiscalTicket}));
    }
    private static async Task<IResult> SaleAsync(Guid saleId,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)
    {var sale=await FindSaleAsync(db,accessor,saleId,ct);return sale is null?Error(404,"RETURN_SALE_NOT_FOUND"):Results.Ok(await SaleResponseAsync(db,sale,ct));}
    private static async Task<IResult> ListAsync(PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct,Guid? saleId=null,int skip=0)
    {
        if(skip<0)return Error(400,"RETURN_SEARCH_INVALID");
        var query=db.SaleReturns.AsNoTracking().Where(r=>r.CompanyId==accessor.Context.CompanyId&&r.BranchId==accessor.Context.BranchId);
        if(saleId is {} sale)query=query.Where(r=>r.SaleId==sale);
        return Results.Ok(await query.OrderByDescending(r=>r.CreatedAtUtc).ThenBy(r=>r.Id).Skip(skip).Take(30)
            .Select(r=>new{r.Id,r.Number,r.SaleId,r.Total,r.Reason,r.CreatedAtUtc,r.CompletedAtUtc,r.CanceledAtUtc}).ToArrayAsync(ct));
    }
    private static async Task<IResult> GetAsync(Guid id,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)
    {var returned=await FindReturnAsync(db,accessor,id,ct);return returned is null?Error(404,"RETURN_NOT_FOUND"):Results.Ok(await ResponseAsync(db,returned,ct));}
    private static async Task<IResult> PreviewAsync(PreviewRequest request,PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)
    {
        var sale=await FindSaleAsync(db,accessor,request.SaleId,ct);if(sale is null)return Error(404,"RETURN_SALE_NOT_FOUND");
        var lines=await BuildLinesAsync(db,sale,request.Lines,ct);return Results.Ok(new{total=lines.Sum(l=>l.Total),lines});
    }
    private static async Task<IResult> CreateAsync(CreateRequest request,PlatformAccessDbContext db,OperationalContextAccessor accessor,TimeProvider time,CancellationToken ct)
    {
        if(request.OperationId==Guid.Empty||request.Refunds is null||request.Refunds.Count>50||request.Refunds.Any(r=>r is null)||request.Lines is null||request.Lines.Any(l=>l is null)||request.Reason?.Trim().Length is not (>=5 and <=240))return Error(400,"RETURN_INVALID");
        var terminal=accessor.TerminalId??throw new InvalidOperationException("RETURN_TERMINAL_REQUIRED");
        var hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{request.SaleId,reason=request.Reason.Trim(),lines=request.Lines.OrderBy(l=>l.SaleLineId),refunds=request.Refunds.OrderBy(r=>r.SalePaymentId),request.AccountAmount,request.ExpectedTotal}))));
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
        var existing=await db.SaleReturns.Include(r=>r.Lines).Include(r=>r.Refunds).SingleOrDefaultAsync(r=>r.CompanyId==accessor.Context.CompanyId&&r.OperationId==request.OperationId,ct);
        if(existing is not null)return existing.RequestHash==hash&&existing.BranchId==accessor.Context.BranchId?Results.Ok(await ResponseAsync(db,existing,ct)):Error(409,"RETURN_OPERATION_CHANGED");
        var shift=await OpenShiftAsync(db,accessor,ct);if(shift is null)return Error(409,"RETURN_OPEN_CASH_REQUIRED");
        var sale=await FindSaleAsync(db,accessor,request.SaleId,ct);if(sale is null)return Error(404,"RETURN_SALE_NOT_FOUND");
        if(sale.DocumentType!=SaleDocumentType.NonFiscalTicket&&!await db.FiscalDocuments.AnyAsync(d=>d.CompanyId==sale.CompanyId&&d.SaleId==sale.Id&&d.SaleReturnId==null&&d.Status==FiscalDocumentStatus.Authorized,ct))return Error(409,"RETURN_ORIGINAL_FISCAL_DOCUMENT_REQUIRED");
        var lines=await BuildLinesAsync(db,sale,request.Lines,ct);
        if(lines.Sum(l=>l.Total)!=request.ExpectedTotal)return Error(409,"RETURN_AMOUNT_CHANGED");
        if(request.Refunds.Select(r=>r.SalePaymentId).Distinct().Count()!=request.Refunds.Count)return Error(400,"RETURN_DUPLICATE_OR_INVALID_CHOICES");
        var previous=await PreviousAsync(db,sale,ct);var refunds=new List<SaleReturnRefund>();
        foreach(var choice in request.Refunds)
        {
            var payment=sale.Payments.SingleOrDefault(p=>p.Id==choice.SalePaymentId)??throw new ArgumentException("RETURN_PAYMENT_INVALID");
            SaleReturnCalculation.ValidatePayment(payment.AppliedAmount,previous.SelectMany(r=>r.Refunds).Where(r=>r.SalePaymentId==payment.Id).Sum(r=>r.Amount),choice.Amount);
            refunds.Add(new SaleReturnRefund(payment.Id,payment.Method,choice.Amount));
        }
        if(request.AccountAmount<0||decimal.Round(request.AccountAmount,2)!=request.AccountAmount||request.AccountAmount+previous.Sum(r=>r.AccountAmount)>sale.AccountChargeAmount+sale.CreditAppliedAmount||request.AccountAmount>0&&sale.CustomerId is null)return Error(400,"RETURN_ACCOUNT_LIMIT");
        var returned=new SaleReturn(sale.CompanyId,sale.BranchId,sale.Id,accessor.Context.UserId,shift.Id,terminal,request.OperationId,hash,request.Reason,
            sale.DocumentType!=SaleDocumentType.NonFiscalTicket,lines.Select(l=>new SaleReturnLine(l)).ToArray(),refunds,request.AccountAmount,time.GetUtcNow());
        db.SaleReturns.Add(returned);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        return Results.Ok(await ResponseAsync(db,returned,ct));
    }
    private static async Task<ReturnLineAmounts[]> BuildLinesAsync(PlatformAccessDbContext db,ConfirmedSale sale,IReadOnlyList<LineChoice>? choices,CancellationToken ct)
    {
        if(choices is null||choices.Any(c=>c is null))throw new ArgumentException("RETURN_INVALID");SaleReturnCalculation.ValidateChoices(choices.Select(c=>c.SaleLineId).ToArray());
        var previous=(await PreviousAsync(db,sale,ct)).SelectMany(r=>r.Lines).Select(l=>l.Amounts()).ToArray();
        return choices.Select(c=>SaleReturnCalculation.Line(sale.Lines.SingleOrDefault(l=>l.Id==c.SaleLineId)??throw new ArgumentException("RETURN_LINE_INVALID"),c.Quantity,c.Restock,previous)).ToArray();
    }
    private static Task<ConfirmedSale?> FindSaleAsync(PlatformAccessDbContext db,OperationalContextAccessor accessor,Guid id,CancellationToken ct)
        =>db.ConfirmedSales.AsNoTracking().AsSplitQuery().Include(s=>s.Lines).Include(s=>s.Payments).SingleOrDefaultAsync(s=>s.Id==id&&s.CompanyId==accessor.Context.CompanyId&&s.BranchId==accessor.Context.BranchId,ct);
    private static Task<SaleReturn?> FindReturnAsync(PlatformAccessDbContext db,OperationalContextAccessor accessor,Guid id,CancellationToken ct)
        =>db.SaleReturns.AsSplitQuery().Include(r=>r.Lines).Include(r=>r.Refunds).SingleOrDefaultAsync(r=>r.Id==id&&r.CompanyId==accessor.Context.CompanyId&&r.BranchId==accessor.Context.BranchId,ct);
    private static Task<SaleReturn[]> PreviousAsync(PlatformAccessDbContext db,ConfirmedSale sale,CancellationToken ct)
        =>db.SaleReturns.AsNoTracking().AsSplitQuery().Include(r=>r.Lines).Include(r=>r.Refunds).Where(r=>r.CompanyId==sale.CompanyId&&r.SaleId==sale.Id&&r.CanceledAtUtc==null).ToArrayAsync(ct);
    private static Task<CashierShift?> OpenShiftAsync(PlatformAccessDbContext db,OperationalContextAccessor accessor,CancellationToken ct)
        =>db.CashierShifts.SingleOrDefaultAsync(s=>s.CompanyId==accessor.Context.CompanyId&&s.BranchId==accessor.Context.BranchId&&s.CashierId==accessor.Context.UserId&&s.PosTerminalId==accessor.TerminalId&&s.Status==CashierShiftStatus.Open,ct);
    private static async Task<object> SaleResponseAsync(PlatformAccessDbContext db,ConfirmedSale sale,CancellationToken ct)
    {
        var previous=await PreviousAsync(db,sale,ct);var used=previous.SelectMany(r=>r.Lines).ToArray();
        var document=await db.FiscalDocuments.AsNoTracking().Where(d=>d.CompanyId==sale.CompanyId&&d.SaleId==sale.Id&&d.SaleReturnId==null&&d.Status==FiscalDocumentStatus.Authorized).FirstOrDefaultAsync(ct);
        return new{sale.Id,sale.Total,date=sale.ConfirmedAtUtc,customer=sale.RecipientName??sale.CustomerName??"Consumidor final",document=sale.RecipientDocumentNumber,
            fiscalRequired=sale.DocumentType!=SaleDocumentType.NonFiscalTicket,originalAuthorized=document is not null,
            receipt=document is null?(sale.DocumentType==SaleDocumentType.NonFiscalTicket?"Ticket sin numeración fiscal":"Venta sin autorización fiscal"):$"{document.PointOfSale:D5}-{document.Number:D8}",
            accountAvailable=sale.AccountChargeAmount+sale.CreditAppliedAmount-previous.Sum(r=>r.AccountAmount),
            lines=sale.Lines.Select(l=>new{l.Id,code=l.ProductCode,name=l.ProductName,l.Unit,l.Quantity,l.UnitPrice,total=l.NetAfterDiscount??l.LineTotal,
                returnedQuantity=used.Where(u=>u.SaleLineId==l.Id).Sum(u=>u.Quantity),returnedAmount=used.Where(u=>u.SaleLineId==l.Id).Sum(u=>u.Total),
                availableQuantity=l.Quantity-used.Where(u=>u.SaleLineId==l.Id).Sum(u=>u.Quantity),unitSale=l.SaleMode==ProductSaleMode.Unit,trackedPiece=l.InventoryPieceId is not null}),
            payments=sale.Payments.Where(p=>p.AppliedAmount>0).Select(p=>new{p.Id,method=MethodCode(p.Method),amount=p.AppliedAmount,available=p.AppliedAmount-previous.SelectMany(r=>r.Refunds).Where(r=>r.SalePaymentId==p.Id).Sum(r=>r.Amount)})};
    }
    private static async Task<object> ResponseAsync(PlatformAccessDbContext db,SaleReturn r,CancellationToken ct)
    {
        var sale=await db.ConfirmedSales.AsNoTracking().Include(s=>s.Lines).SingleAsync(s=>s.Id==r.SaleId&&s.CompanyId==r.CompanyId,ct);
        var fiscal=await db.FiscalDocuments.AsNoTracking().Where(d=>d.CompanyId==r.CompanyId&&d.SaleReturnId==r.Id).OrderByDescending(d=>d.CreatedAtUtc).FirstOrDefaultAsync(ct);
        return new{r.Id,r.Number,r.SaleId,r.Reason,r.Total,r.AccountAmount,r.CreatedAtUtc,r.CompletedAtUtc,r.CanceledAtUtc,r.FiscalRequired,
            customer=sale.RecipientName??sale.CustomerName??"Consumidor final",fiscalStatus=!r.FiscalRequired?"NotRequired":fiscal?.Status.ToString()??"NotRequested",
            fiscal=fiscal is null?null:new{fiscal.Id,fiscal.PointOfSale,fiscal.VoucherType,fiscal.Number,fiscal.IssueDate,fiscal.Cae,fiscal.CaeExpiry,fiscal.ErrorCodes},
            lines=r.Lines.Select(l=>new{l.Id,l.SaleLineId,name=sale.Lines.Single(s=>s.Id==l.SaleLineId).ProductName,l.Quantity,l.Restock,l.Total,l.TaxableBase,l.TaxAmount}),
            refunds=r.Refunds.Select(p=>new{p.Id,p.SalePaymentId,method=MethodCode(p.Method),p.Amount,status=p.Status.ToString(),p.Reference,p.ConfirmedAtUtc})};
    }
    private static string MethodCode(PaymentMethod method)=>method switch{PaymentMethod.Cash=>"cash",PaymentMethod.Debit=>"debit",PaymentMethod.Credit=>"credit",PaymentMethod.Transfer=>"transfer",PaymentMethod.Cheque=>"cheque",PaymentMethod.MercadoPago=>"mercadoPago",_=>throw new ArgumentOutOfRangeException(nameof(method))};
    private static IResult Error(int status,string code)=>Results.Json(new{error=new{code,message="No se pudo completar la devolución"}},statusCode:status);
    private sealed record LineChoice(Guid SaleLineId,decimal Quantity,bool Restock);
    private sealed record RefundChoice(Guid SalePaymentId,decimal Amount);
    private sealed record PreviewRequest(Guid SaleId,IReadOnlyList<LineChoice>? Lines);
    private sealed record CreateRequest(Guid OperationId,Guid SaleId,string Reason,decimal ExpectedTotal,IReadOnlyList<LineChoice>? Lines,IReadOnlyList<RefundChoice>? Refunds,decimal AccountAmount=0);
}
