using Carnicerias.Infrastructure;
namespace Carnicerias.Api.Sales;

public static class InventoryPieceSaleQueries
{
    // Historical sales remain immutable. Only a completed, full restock releases their piece.
    public static IQueryable<ConfirmedSaleLine> ActiveInventoryPieceSaleLines(this PlatformAccessDbContext db)
        =>db.ConfirmedSaleLines.Where(line=>line.InventoryPieceId!=null&&!db.SaleReturnLines.Any(returned=>
            returned.SaleLineId==line.Id&&returned.Restock&&returned.Quantity==line.Quantity&&
            db.SaleReturns.Any(header=>header.Id==returned.SaleReturnId&&header.CompanyId==line.CompanyId&&header.SaleId==line.SaleId&&header.CompletedAtUtc!=null)));
}
