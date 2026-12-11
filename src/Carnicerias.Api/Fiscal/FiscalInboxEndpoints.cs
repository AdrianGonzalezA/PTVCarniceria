using System.Text;
using System.Text.Json;
using Carnicerias.Api.History;
using Carnicerias.Api.Organization;
using Carnicerias.Api.Sales;
using Carnicerias.Api.Security;
using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Carnicerias.Api.Fiscal;

public static class FiscalInboxEndpoints
{
    private static readonly JsonSerializerOptions CopyJsonOptions = new(JsonSerializerDefaults.Web);
    public static IEndpointRouteBuilder MapFiscalInboxEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/fiscal-inbox", ListAsync).RequireOperationalContext();
        endpoints.MapGet("/api/sales/{saleId:guid}/fiscal-inbox-document", DocumentAsync).RequireOperationalContext();
        endpoints.MapGet("/api/sales/{saleId:guid}/fiscal-inbox-copy.html",
            (Guid saleId, PlatformAccessDbContext db, OperationalContextAccessor accessor, HttpContext http, CancellationToken ct) => CopyAsync(saleId, false, db, accessor, http, ct)).RequireOperationalContext();
        endpoints.MapGet("/api/sales/{saleId:guid}/fiscal-inbox-copy.pdf",
            (Guid saleId, PlatformAccessDbContext db, OperationalContextAccessor accessor, HttpContext http, CancellationToken ct) => CopyAsync(saleId, true, db, accessor, http, ct)).RequireOperationalContext();
        return endpoints;
    }

    public static IQueryable<ConfirmedSale> ForScope(IQueryable<ConfirmedSale> sales,
        Guid company, Guid branch, Guid cashier, Guid? terminal) => sales.Where(sale =>
        sale.DocumentType != SaleDocumentType.NonFiscalTicket &&
        sale.CompanyId == company && sale.BranchId == branch && sale.CashierId == cashier &&
        sale.PosTerminalId == terminal);

    public static IQueryable<ConfirmedSale> ForNotifications(IQueryable<ConfirmedSale> sales, Guid[] hiddenSaleIds)
        => sales.Where(sale => !hiddenSaleIds.Contains(sale.Id));

    private static IQueryable<ConfirmedSale> VisibleSales(PlatformAccessDbContext db, OperationalContextAccessor accessor)
    {
        var context = accessor.Context;
        return ForScope(db.ConfirmedSales.AsNoTracking(), context.CompanyId, context.BranchId,
            context.UserId, accessor.TerminalId);
    }

    private static async Task<IResult> ListAsync(PlatformAccessDbContext db,
        OperationalContextAccessor accessor, HttpContext http, IConfiguration configuration, CancellationToken ct,
        bool resolved = false, int page = 1)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (page is < 1 or > 100000) return Results.BadRequest();
        var company = accessor.Context.CompanyId;
        var documents = db.FiscalDocuments.AsNoTracking().Where(d => d.CompanyId == company && d.SaleReturnId == null);
        var hidden = configuration.GetSection("FiscalInbox:HiddenSaleIds").Get<Guid[]>() ?? [];
        var sales = ForNotifications(VisibleSales(db, accessor), hidden);
        var pending = sales.Where(s => !documents.Any(d => d.SaleId == s.Id && d.Status == FiscalDocumentStatus.Authorized));
        var pendingCount = await pending.CountAsync(ct);
        var query = resolved ? sales.Where(s => documents.Any(d => d.SaleId == s.Id && d.Status == FiscalDocumentStatus.Authorized)) : pending;
        var totalItems = resolved ? await query.CountAsync(ct) : pendingCount;
        var rows = await query.OrderByDescending(s => s.ConfirmedAtUtc).ThenBy(s => s.Id)
            .Skip((page - 1) * 30).Take(30)
            .Select(s => new {saleId = s.Id, date = s.ConfirmedAtUtc, s.Total,
                recipient = s.RecipientName ?? "Consumidor final", document = s.RecipientDocumentNumber,
                status = documents.Where(d => d.SaleId == s.Id).OrderByDescending(d => d.CreatedAtUtc)
                    .ThenByDescending(d => d.Number).Select(d => (FiscalDocumentStatus?)d.Status).FirstOrDefault()})
            .ToArrayAsync(ct);
        return Results.Ok(new { pendingCount, totalItems, page, pageSize = 30,
            items = rows.Select(row => new {row.saleId, row.date, row.Total, row.recipient, row.document,
                status = row.status?.ToString() ?? "NotRequested"}) });
    }

    private static async Task<IResult> DocumentAsync(Guid saleId, PlatformAccessDbContext db,
        OperationalContextAccessor accessor, HttpContext http, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (!await VisibleSales(db, accessor).AnyAsync(s => s.Id == saleId, ct)) return Results.NotFound();
        return await StoredReceiptBuilder.SaleAsync(accessor.Context.CompanyId, saleId, db, ct);
    }
    private static async Task<IResult> CopyAsync(Guid saleId, bool pdf, PlatformAccessDbContext db,
        OperationalContextAccessor accessor, HttpContext http, CancellationToken ct)
    {
        var result = await DocumentAsync(saleId, db, accessor, http, ct);
        if (result is not IValueHttpResult { Value: {} value } ||
            result is not IStatusCodeHttpResult { StatusCode: 200 }) return result;
        var root = JsonSerializer.SerializeToElement(value, CopyJsonOptions);
        var html = StoredReceiptCopy.Html(root, await CompanyProfileEndpoints.BrandAsync(db, accessor.Context.CompanyId, ct));
        return pdf ? Results.File(await StoredReceiptCopy.PdfAsync(html), "application/pdf", StoredReceiptCopy.FileName(root))
            : Results.Content(html, "text/html", Encoding.UTF8);
    }

}
