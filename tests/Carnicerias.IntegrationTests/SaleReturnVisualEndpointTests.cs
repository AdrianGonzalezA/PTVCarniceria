using Carnicerias.Api.Sales;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Carnicerias.Api.Fiscal;
using Carnicerias.Api.Payments;
using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Npgsql;
namespace Carnicerias.IntegrationTests;

[Collection("DatabaseIntegration")]
public sealed class SaleReturnVisualEndpointTests
{
    [ReturnsApprovedVisualWriteFact]
    public async Task PartialMixedRefundRestocksOnceAndReservesTheRemainingQuantityConcurrently()
    {
        await using var f=await Fixture.CreateAsync();var saleId=await f.SellAsync(false,false);
        var detail=await Ok(await f.Client.GetAsync($"/api/pos/returns/sales/{saleId}"));
        var line=detail.GetProperty("lines")[0].GetProperty("id").GetGuid();var payments=detail.GetProperty("payments").EnumerateArray().ToArray();
        var operation=Guid.NewGuid();var body=new{operationId=operation,saleId,reason="Devolución parcial de prueba",expectedTotal=121m,
            lines=new[]{new{saleLineId=line,quantity=1m,restock=true}},refunds=payments.Select(p=>new{salePaymentId=p.GetProperty("id").GetGuid(),amount=60.5m}).ToArray(),accountAmount=0m};
        var created=await Ok(await f.Client.PostAsJsonAsync("/api/pos/returns",body));var id=created.GetProperty("id").GetGuid();
        var duplicate=await Ok(await f.Client.PostAsJsonAsync("/api/pos/returns",body));Assert.Equal(id,duplicate.GetProperty("id").GetGuid());
        foreach(var refund in created.GetProperty("refunds").EnumerateArray())
        {
            var path=$"/api/pos/returns/{id}/refunds/{refund.GetProperty("id").GetGuid()}";
            using var missingConfirmation=await f.Client.PostAsJsonAsync(path,new{});Assert.Equal(HttpStatusCode.BadRequest,missingConfirmation.StatusCode);
            await Ok(await f.Client.PostAsJsonAsync(path,new{confirmDelivered=true,reference="Constancia externa de prueba"}));
            await Ok(await f.Client.PostAsJsonAsync(path,new{confirmDelivered=true,reference="Constancia externa de prueba"}));
        }
        await Ok(await f.Client.PostAsJsonAsync($"/api/pos/returns/{id}/complete",new{}));
        await Ok(await f.Client.PostAsJsonAsync($"/api/pos/returns/{id}/complete",new{}));
        await using(var db=f.Db())
        {
            Assert.Equal(9m,(await db.BranchInventoryBalances.SingleAsync(b=>b.CompanyId==f.Company.Id)).OnHand);
            Assert.Equal(2,await db.CashLedgerMovements.CountAsync(m=>m.CompanyId==f.Company.Id&&m.Kind==CashLedgerMovementKind.SaleReturnRefund));
            Assert.Equal(-121m,await db.CashLedgerMovements.Where(m=>m.CompanyId==f.Company.Id&&m.Kind==CashLedgerMovementKind.SaleReturnRefund).SumAsync(m=>m.AmountDelta));
            Assert.Equal(1060.5m,await db.CashLedgerMovements.Where(m=>m.CompanyId==f.Company.Id&&m.Method==PaymentMethod.Cash).SumAsync(m=>m.AmountDelta));
            Assert.Single(await db.InventoryMovements.Where(m=>m.CompanyId==f.Company.Id&&m.Kind==InventoryMovementKind.SaleReturn).ToArrayAsync());
        }
        object Remaining()=>new{operationId=Guid.NewGuid(),saleId,reason="Segunda devolución concurrente",expectedTotal=121m,
            lines=new[]{new{saleLineId=line,quantity=1m,restock=false}},refunds=payments.Select(p=>new{salePaymentId=p.GetProperty("id").GetGuid(),amount=60.5m}).ToArray(),accountAmount=0m};
        var attempts=await Task.WhenAll(f.Client.PostAsJsonAsync("/api/pos/returns",Remaining()),f.Client.PostAsJsonAsync("/api/pos/returns",Remaining()));
        Assert.Single(attempts,r=>r.StatusCode==HttpStatusCode.OK);Assert.Single(attempts,r=>r.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.BadRequest);
        foreach(var response in attempts)response.Dispose();
        var final=await Ok(await f.Client.GetAsync($"/api/pos/returns/sales/{saleId}"));Assert.Equal(0m,final.GetProperty("lines")[0].GetProperty("availableQuantity").GetDecimal());
        using var foreign=await f.Client.GetAsync($"/api/pos/returns/sales/{Guid.NewGuid()}");Assert.Equal(HttpStatusCode.NotFound,foreign.StatusCode);
    }
    [ReturnsApprovedVisualWriteFact]
    public async Task AccountReturnReducesDebtThenCreatesSpendableCreditAfterDebtWasPaid()
    {
        await using var f=await Fixture.CreateAsync();var saleId=await f.SellAsync(false,true);
        var detail=await Ok(await f.Client.GetAsync($"/api/pos/returns/sales/{saleId}"));var line=detail.GetProperty("lines")[0].GetProperty("id").GetGuid();
        async Task ReturnOne(){var r=await Ok(await f.Client.PostAsJsonAsync("/api/pos/returns",new{operationId=Guid.NewGuid(),saleId,reason="Devolución de venta a cuenta",expectedTotal=121m,lines=new[]{new{saleLineId=line,quantity=1m,restock=false}},refunds=Array.Empty<object>(),accountAmount=121m}));await Ok(await f.Client.PostAsJsonAsync($"/api/pos/returns/{r.GetProperty("id").GetGuid()}/complete",new{}));}
        await ReturnOne();var account=await Ok(await f.Client.GetAsync($"/api/customers/{f.Customer.Id}/account"));Assert.Equal(121m,account.GetProperty("totalDebt").GetDecimal());Assert.Equal(0m,account.GetProperty("creditAvailable").GetDecimal());
        await Ok(await f.Client.PostAsJsonAsync($"/api/customers/{f.Customer.Id}/collections",new{operationId=Guid.NewGuid(),method="cash",amount=121m}),HttpStatusCode.Created);
        await ReturnOne();account=await Ok(await f.Client.GetAsync($"/api/customers/{f.Customer.Id}/account"));Assert.Equal(0m,account.GetProperty("totalDebt").GetDecimal());Assert.Equal(121m,account.GetProperty("creditAvailable").GetDecimal());
        await using(var check=f.Db()){var receipt=await check.CustomerCollectionReceipts.SingleAsync(c=>c.CompanyId==f.Company.Id);foreach(var kind in new[]{"refund","reallocate"}){using var correction=await f.Client.PostAsJsonAsync($"/api/customers/collections/{receipt.Id}/corrections",new{operationId=Guid.NewGuid(),kind,reason="Corrección posterior a devolución",targetCustomerId=kind=="reallocate"?(Guid?)f.Customer.Id:null});Assert.Equal(HttpStatusCode.Conflict,correction.StatusCode);Assert.Contains("COLLECTION_RETURN_CREDIT_LINKED",await correction.Content.ReadAsStringAsync());}}
        var admin=await Ok(await f.Client.GetAsync($"/api/admin/accounts/{f.Customer.Id}"));Assert.Equal(2,admin.GetProperty("returnCredits").GetArrayLength());Assert.Equal(242m,admin.GetProperty("sales").GetProperty("items")[0].GetProperty("originalAmount").GetDecimal());
        await f.SellAsync(false,false,1m,121m);account=await Ok(await f.Client.GetAsync($"/api/customers/{f.Customer.Id}/account"));Assert.Equal(0m,account.GetProperty("creditAvailable").GetDecimal());
        await using var db=f.Db();Assert.Equal(2,await db.CustomerSaleReturnCredits.CountAsync(c=>c.CompanyId==f.Company.Id));Assert.Empty(await db.CashLedgerMovements.Where(m=>m.CompanyId==f.Company.Id&&m.Kind==CashLedgerMovementKind.SaleReturnRefund).ToArrayAsync());
    }
    [ReturnsApprovedVisualWriteFact]
    public async Task FiscalReturnKeepsOriginalInvoiceAndDeductsTheAuthorizedCreditNoteFromVatBook()
    {
        await using var f=await Fixture.CreateAsync();var saleId=await f.SellAsync(true,false);
        await Ok(await f.Client.PostAsJsonAsync($"/api/sales/{saleId}/fiscal-document",new{}));
        var detail=await Ok(await f.Client.GetAsync($"/api/pos/returns/sales/{saleId}"));var line=detail.GetProperty("lines")[0].GetProperty("id").GetGuid();
        var r=await Ok(await f.Client.PostAsJsonAsync("/api/pos/returns",new{operationId=Guid.NewGuid(),saleId,reason="Nota de crédito parcial de prueba",expectedTotal=121m,lines=new[]{new{saleLineId=line,quantity=1m,restock=false}},refunds=detail.GetProperty("payments").EnumerateArray().Select(p=>new{salePaymentId=p.GetProperty("id").GetGuid(),amount=60.5m}).ToArray(),accountAmount=0m}));var id=r.GetProperty("id").GetGuid();var refundId=r.GetProperty("refunds")[0].GetProperty("id").GetGuid();
        var receiptUrl = $"/api/pos/returns/{id}/credit-note-receipt";
        using (var pendingReceipt = await f.Client.GetAsync(receiptUrl))
            Assert.Equal(HttpStatusCode.Conflict, pendingReceipt.StatusCode);
        using var premature=await f.Client.PostAsJsonAsync($"/api/pos/returns/{id}/refunds/{refundId}",new{confirmDelivered=true,reference="Prueba"});Assert.Equal(HttpStatusCode.Conflict,premature.StatusCode);
        var issued=await Ok(await f.Client.PostAsJsonAsync($"/api/pos/returns/{id}/credit-note",new{}));Assert.Equal("Authorized",issued.GetProperty("fiscalStatus").GetString());Assert.Equal(8,issued.GetProperty("fiscal").GetProperty("voucherType").GetInt32());
        await Ok(await f.Client.PostAsJsonAsync($"/api/pos/returns/{id}/credit-note",new{}));Assert.Equal(1,f.Handler.CreditNoteRequests);
        await using(var dates=f.Db()){var note=await dates.FiscalDocuments.SingleAsync(d=>d.SaleReturnId==id&&d.CompanyId==f.Company.Id);Assert.Equal(new DateOnly(2020,1,1),note.IssuerActivityStartDate);}

        Assert.Contains("CbtesAsoc",f.Handler.LastCreditNote);Assert.Contains("<Tipo>6</Tipo>",f.Handler.LastCreditNote);
        var original=await Ok(await f.Client.GetAsync($"/api/sales/{saleId}/fiscal-document"));Assert.Equal(6,original.GetProperty("voucherType").GetInt32());Assert.Equal(242m,original.GetProperty("total").GetDecimal());
        var receipt = await Ok(await f.Client.GetAsync(receiptUrl));
        var receiptSale = receipt.GetProperty("sale");
        var receiptFiscal = receipt.GetProperty("fiscal");
        var creditInfo = receipt.GetProperty("creditNote");
        Assert.Equal(121m, receiptSale.GetProperty("total").GetDecimal());
        Assert.Equal(121m, receiptSale.GetProperty("lines").EnumerateArray().Sum(l => l.GetProperty("lineTotal").GetDecimal()));
        Assert.Equal("Authorized", receiptFiscal.GetProperty("status").GetString());
        Assert.Equal(saleId, receiptFiscal.GetProperty("saleId").GetGuid());
        Assert.Equal(8, receiptFiscal.GetProperty("voucherType").GetInt32());
        Assert.Equal("2020-01-01",receiptFiscal.GetProperty("issuerActivityStartDate").GetString());
        Assert.Equal(id, creditInfo.GetProperty("returnId").GetGuid());
        Assert.Equal(6, creditInfo.GetProperty("originalVoucherType").GetInt32());
        Assert.Equal(original.GetProperty("number").GetInt64(), creditInfo.GetProperty("originalNumber").GetInt64());
        Assert.Equal(1, f.Handler.CreditNoteRequests);
        await using (var check = f.Db())
            Assert.False(await check.CashLedgerMovements.AnyAsync(m => m.CompanyId == f.Company.Id &&
                m.SaleId == saleId && m.Kind == CashLedgerMovementKind.SaleReturnRefund));
        var today=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3));var book=await Ok(await f.Client.GetAsync($"/api/admin/fiscal-sales-book?from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}"));
        Assert.Equal(121m,book.GetProperty("totals").GetProperty("completeTotal").GetDecimal());Assert.Equal(21m,book.GetProperty("totals").GetProperty("vatAmount").GetDecimal());Assert.Contains(book.GetProperty("items").EnumerateArray(),i=>i.GetProperty("documentType").GetString()=="creditNote"&&i.GetProperty("total").GetDecimal()==-121m);
    }
    [ReturnsApprovedVisualWriteFact]
    public async Task ACompletelyRestockedPieceCanBeSoldAgainButCannotBeReservedTwice()
    {
        await using var f=await Fixture.CreateAsync(true);Guid pieceId;
        await using(var db=f.Db()){var profile=new BarcodeProfile(f.Company.Id,"Pieza returns",1,"pro_identif(6) peso(5)","peso",3,DateTime.UtcNow);db.BarcodeProfiles.Add(profile);var movement=await db.InventoryMovements.FirstAsync(m=>m.CompanyId==f.Company.Id);var piece=new InventoryPiece(f.Company.Id,f.Branch.Id,f.Product.Id,profile.Id,f.User.Id,Guid.NewGuid(),movement.Id,"fixture","123456","12345601000",1m,DateTimeOffset.UtcNow);db.InventoryPieces.Add(piece);pieceId=piece.Id;var balance=await db.BranchInventoryBalances.SingleAsync(i=>i.CompanyId==f.Company.Id);balance.SetQuantities(10,0,protectedOnHand:1);await db.SaveChangesAsync();}
        var saleId=await f.SellAsync(false,false,1m,0,pieceId);using(var sold=await f.Client.GetAsync("/api/pos/pieces/lookup?code=12345601000"))Assert.Equal(HttpStatusCode.Conflict,sold.StatusCode);
        var detail=await Ok(await f.Client.GetAsync($"/api/pos/returns/sales/{saleId}"));var line=detail.GetProperty("lines")[0].GetProperty("id").GetGuid();
        var returned=await Ok(await f.Client.PostAsJsonAsync("/api/pos/returns",new{operationId=Guid.NewGuid(),saleId,reason="Devolución íntegra de pieza trazable",expectedTotal=121m,lines=new[]{new{saleLineId=line,quantity=1m,restock=true}},refunds=detail.GetProperty("payments").EnumerateArray().Select(p=>new{salePaymentId=p.GetProperty("id").GetGuid(),amount=p.GetProperty("available").GetDecimal()}).ToArray(),accountAmount=0m}));var returnId=returned.GetProperty("id").GetGuid();
        foreach(var refund in returned.GetProperty("refunds").EnumerateArray())await Ok(await f.Client.PostAsJsonAsync($"/api/pos/returns/{returnId}/refunds/{refund.GetProperty("id").GetGuid()}",new{confirmDelivered=true,reference="Reintegro de pieza confirmado"}));
        await Ok(await f.Client.PostAsJsonAsync($"/api/pos/returns/{returnId}/complete",new{}));await Ok(await f.Client.GetAsync("/api/pos/pieces/lookup?code=12345601000"));
        var draft=await Ok(await f.Client.PutAsJsonAsync("/api/sales/draft",new{priceListId=f.List.Id,lines=new[]{new{productId=f.Product.Id,quantity=1m,inventoryPieceId=pieceId}}}));
        using(var duplicate=await f.Client.PutAsJsonAsync("/api/sales/drafts/B",new{priceListId=f.List.Id,lines=new[]{new{productId=f.Product.Id,quantity=1m,inventoryPieceId=pieceId}}})){Assert.Equal(HttpStatusCode.Conflict,duplicate.StatusCode);Assert.Contains("PIECE_ALREADY_USED",await duplicate.Content.ReadAsStringAsync());}
        await Ok(await f.Client.PostAsJsonAsync($"/api/sales/drafts/{draft.GetProperty("id").GetGuid()}/confirmation",new{payments=new[]{new{method="cash",amount=121m}},documentType="nonFiscalTicket",recipientTaxStatus="finalConsumer"}),HttpStatusCode.Created);
        await using(var db=f.Db()){Assert.Equal(2,await db.ConfirmedSaleLines.CountAsync(l=>l.InventoryPieceId==pieceId));Assert.Single(await db.ActiveInventoryPieceSaleLines().Where(l=>l.InventoryPieceId==pieceId).ToArrayAsync());Assert.Equal(InventoryPieceStatus.Sold,(await db.InventoryPieces.SingleAsync(p=>p.Id==pieceId)).Status);}
    }
    [ReturnsApprovedVisualWriteFact]
    public async Task CompletingAThreeProductReturnRestocksEachProductExactlyOnce()
    {
        await using var f = await Fixture.CreateAsync();
        var quantities = new Dictionary<Guid, decimal> { [f.Product.Id] = 1m };
        await using (var setup = f.Db())
        {
            var effectiveFrom = DateTimeOffset.UtcNow.AddMinutes(-1);
            foreach (var units in new[] { 2, 3 })
            {
                var product = new CatalogProduct(f.Company.Id, f.Product.CategoryId,
                    $"RET-MULTI-{units}", $"Producto para reposición {units}", "u", ProductSaleMode.Unit, null);
                var balance = new BranchInventoryBalance(f.Company.Id, f.Branch.Id, product.Id);
                balance.SetQuantities(10m, 0m);
                setup.AddRange(product, balance,
                    new ProductPrice(f.Company.Id, f.List.Id, product.Id, 121m, effectiveFrom, f.User.Id),
                    new ProductTaxRule(f.Company.Id, product.Id, SaleTaxTreatment.Taxed, 21m, f.User.Id, effectiveFrom),
                    new InventoryMovement(f.Company.Id, f.Branch.Id, product.Id, f.User.Id, Guid.NewGuid(),
                        InventoryMovementKind.OpeningBalance, 10m, "Stock inicial de prueba", effectiveFrom));
                quantities.Add(product.Id, units);
            }
            await setup.SaveChangesAsync();
        }

        var draft = await Ok(await f.Client.PutAsJsonAsync("/api/sales/draft", new
        {
            priceListId = f.List.Id,
            lines = quantities.Select(item => new { productId = item.Key, quantity = item.Value }).ToArray()
        }));
        var draftId = draft.GetProperty("id").GetGuid();
        var total = quantities.Values.Sum() * 121m;
        var sale = await Ok(await f.Client.PostAsJsonAsync($"/api/sales/drafts/{draftId}/confirmation", new
        {
            payments = new[] { new { method = "cash", amount = total } },
            documentType = "electronicInvoice", recipientTaxStatus = "finalConsumer"
        }), HttpStatusCode.Created);
        var saleId = sale.GetProperty("id").GetGuid();
        await Ok(await f.Client.PostAsJsonAsync($"/api/sales/{saleId}/fiscal-document", new {}));
        var detail = await Ok(await f.Client.GetAsync($"/api/pos/returns/sales/{saleId}"));
        var returned = await Ok(await f.Client.PostAsJsonAsync("/api/pos/returns", new
        {
            operationId = Guid.NewGuid(), saleId, reason = "Reposición de los tres artículos",
            expectedTotal = total,
            lines = detail.GetProperty("lines").EnumerateArray().Select(line => new
            {
                saleLineId = line.GetProperty("id").GetGuid(),
                quantity = line.GetProperty("quantity").GetDecimal(), restock = true
            }).ToArray(),
            refunds = new[] { new { salePaymentId = detail.GetProperty("payments")[0].GetProperty("id").GetGuid(), amount = total } }
        }));
        var returnId = returned.GetProperty("id").GetGuid();
        var creditNote = await Ok(await f.Client.PostAsJsonAsync($"/api/pos/returns/{returnId}/credit-note", new {}));
        Assert.Equal("Authorized", creditNote.GetProperty("fiscalStatus").GetString());
        var refundId = returned.GetProperty("refunds")[0].GetProperty("id").GetGuid();
        var refunded = await Ok(await f.Client.PostAsJsonAsync($"/api/pos/returns/{returnId}/refunds/{refundId}",
            new { confirmDelivered = true }));
        Assert.Equal("Completed", refunded.GetProperty("refunds")[0].GetProperty("status").GetString());

        var path = $"/api/pos/returns/{returnId}/complete";
        var completed = await Ok(await f.Client.PostAsJsonAsync(path, new {}));
        var repeated = await Ok(await f.Client.PostAsJsonAsync(path, new {}));
        Assert.Equal(returnId, repeated.GetProperty("id").GetGuid());
        Assert.Equal(JsonValueKind.String, completed.GetProperty("completedAtUtc").ValueKind);
        Assert.Equal(JsonValueKind.String, repeated.GetProperty("completedAtUtc").ValueKind);

        await using var check = f.Db();
        var movements = await check.InventoryMovements
            .Where(m => m.CompanyId == f.Company.Id && m.BranchId == f.Branch.Id && m.Kind == InventoryMovementKind.SaleReturn)
            .ToArrayAsync();
        Assert.Equal(3, movements.Length);
        Assert.Equal(3, movements.Select(m => m.OperationId).Distinct().Count());
        var balances = await check.BranchInventoryBalances
            .Where(b => b.CompanyId == f.Company.Id && b.BranchId == f.Branch.Id).ToDictionaryAsync(b => b.ProductId);
        foreach (var (productId, quantity) in quantities)
        {
            Assert.Equal(quantity, Assert.Single(movements, m => m.ProductId == productId).QuantityDelta);
            Assert.Equal(10m, balances[productId].OnHand);
            Assert.Equal(0m, balances[productId].Reserved);
        }
        var refundMovement = await check.CashLedgerMovements.SingleAsync(m =>
            m.CompanyId == f.Company.Id && m.SaleId == saleId && m.Kind == CashLedgerMovementKind.SaleReturnRefund);
        Assert.Equal(-total, refundMovement.AmountDelta);
    }
    [ReturnsApprovedVisualWriteFact]
    public async Task AdminReprintsReadStoredTicketsInvoicesAndCreditNotesWithoutFinancialChanges()
    {
        await using var f=await Fixture.CreateAsync();var ticket=await f.SellAsync(false,false,1m,repeatedCash:true);var invoice=await f.SellAsync(true,false,1m);
        await using(var seed=f.Db()){await seed.ConfirmedSales.Where(s=>s.Id==ticket).ExecuteUpdateAsync(u=>u.SetProperty(s=>s.RecipientName,"Cliente Reimpresión Demo").SetProperty(s=>s.RecipientDocumentNumber,"20164755100"));}
        var authorized=await Ok(await f.Client.PostAsJsonAsync($"/api/sales/{invoice}/fiscal-document",new{}));
        var pending=await f.SellAsync(true,false,1m);
        var detail=await Ok(await f.Client.GetAsync($"/api/pos/returns/sales/{invoice}"));var line=detail.GetProperty("lines")[0].GetProperty("id").GetGuid();
        var returned=await Ok(await f.Client.PostAsJsonAsync("/api/pos/returns",new{operationId=Guid.NewGuid(),saleId=invoice,reason="Devolución para probar reimpresión",expectedTotal=121m,lines=new[]{new{saleLineId=line,quantity=1m,restock=false}},refunds=detail.GetProperty("payments").EnumerateArray().Select(p=>new{salePaymentId=p.GetProperty("id").GetGuid(),amount=60.5m}).ToArray(),accountAmount=0m}));var returnId=returned.GetProperty("id").GetGuid();
        await Ok(await f.Client.PostAsJsonAsync($"/api/pos/returns/{returnId}/credit-note",new{}));
        var list=await Ok(await f.Client.GetAsync("/api/admin/receipts"));Assert.Equal(4,list.GetProperty("totalItems").GetInt64());
        Assert.Contains(list.GetProperty("items").EnumerateArray(),i=>i.GetProperty("sourceId").GetGuid()==pending&&!i.GetProperty("canReprint").GetBoolean());
        var copy=await Ok(await f.Client.GetAsync($"/api/admin/receipts/sales/{invoice}/document"));Assert.Equal(121m,copy.GetProperty("sale").GetProperty("total").GetDecimal());Assert.Equal(authorized.GetProperty("cae").GetString(),copy.GetProperty("fiscal").GetProperty("cae").GetString());
        var internalTicket=await Ok(await f.Client.GetAsync($"/api/admin/receipts/sales/{ticket}/document"));Assert.Equal(JsonValueKind.Null,internalTicket.GetProperty("fiscal").ValueKind);Assert.Equal(2,internalTicket.GetProperty("sale").GetProperty("payments").GetArrayLength());Assert.All(internalTicket.GetProperty("sale").GetProperty("payments").EnumerateArray(),p=>Assert.Equal("cash",p.GetProperty("method").GetString()));
        var lookup=await Ok(await f.Client.GetAsync("/api/admin/history/search-options?kind=products&q="+Uri.EscapeDataString(f.Product.Code)));Assert.Single(lookup.EnumerateArray());Assert.Equal(f.Product.Id,lookup[0].GetProperty("id").GetGuid());
        using(var blocked=await f.Client.GetAsync($"/api/admin/receipts/sales/{pending}/document"))Assert.Equal(HttpStatusCode.Conflict,blocked.StatusCode);
        foreach(var term in new[]{"reimpresión demo","20164755100","20-16475510-0"}){var found=await Ok(await f.Client.GetAsync("/api/admin/receipts?search="+Uri.EscapeDataString(term)));Assert.Equal(1,found.GetProperty("totalItems").GetInt64());Assert.Equal(ticket,found.GetProperty("items")[0].GetProperty("sourceId").GetGuid());}
        using(var html=await f.Client.GetAsync($"/api/admin/receipts/sales/{ticket}/copy.html")){Assert.Equal(HttpStatusCode.OK,html.StatusCode);var body=await html.Content.ReadAsStringAsync();Assert.Contains("80.01mm 297.18mm",body);Assert.DoesNotContain(ticket.ToString(),body);}
        using(var pdf=await f.Client.GetAsync($"/api/admin/receipts/sales/{ticket}/copy.pdf")){Assert.Equal(HttpStatusCode.OK,pdf.StatusCode);Assert.Matches(@"/MediaBox\s*\[0 0 226\.8 842\.4\]",System.Text.Encoding.Latin1.GetString(await pdf.Content.ReadAsByteArrayAsync()));}
        using(var html=await f.Client.GetAsync($"/api/admin/receipts/sales/{invoice}/copy.html")){Assert.Equal(HttpStatusCode.OK,html.StatusCode);Assert.Equal("text/html",html.Content.Headers.ContentType?.MediaType);var body=await html.Content.ReadAsStringAsync();Assert.Contains("REIMPRESIÓN",body);Assert.Contains(authorized.GetProperty("cae").GetString()!,body);Assert.Contains("data:image/png;base64,",body);}
        using(var pdf=await f.Client.GetAsync($"/api/admin/receipts/returns/{returnId}/copy.pdf")){Assert.Equal(HttpStatusCode.OK,pdf.StatusCode);Assert.Equal("application/pdf",pdf.Content.Headers.ContentType?.MediaType);var bytes=await pdf.Content.ReadAsByteArrayAsync();Assert.True(bytes.Length>100);Assert.Equal("%PDF",System.Text.Encoding.ASCII.GetString(bytes,0,4));}
        using(var deniedCopy=await f.Client.GetAsync($"/api/admin/receipts/sales/{pending}/copy.pdf"))Assert.Equal(HttpStatusCode.Conflict,deniedCopy.StatusCode);
        var notes=await Ok(await f.Client.GetAsync("/api/admin/receipts?kind=creditNote"));Assert.Equal(1,notes.GetProperty("totalItems").GetInt64());
        foreach(var prefix in new[]{"DEV ","Devolución ","Devolucion "}){var found=await Ok(await f.Client.GetAsync("/api/admin/receipts?search="+Uri.EscapeDataString(prefix+returned.GetProperty("number").GetInt64())));Assert.Equal(1,found.GetProperty("totalItems").GetInt64());Assert.Equal(returnId,found.GetProperty("items")[0].GetProperty("sourceId").GetGuid());}
        var searched=await Ok(await f.Client.GetAsync($"/api/admin/receipts?kind=electronicInvoice&search={authorized.GetProperty("pointOfSale").GetInt32():D5}-{authorized.GetProperty("number").GetInt64():D8}"));Assert.Equal(1,searched.GetProperty("totalItems").GetInt64());
        await using(var db=f.Db()){var permission=await db.Permissions.SingleAsync(p=>p.Code==PlatformPermissionCatalog.PosSalesReturn);await db.RolePermissions.Where(p=>p.RoleId==f.Role.Id&&p.PermissionId==permission.Id).ExecuteDeleteAsync();}
        var note=await Ok(await f.Client.GetAsync($"/api/admin/receipts/returns/{returnId}/document"));Assert.Equal(8,note.GetProperty("fiscal").GetProperty("voucherType").GetInt32());Assert.Equal(invoice,note.GetProperty("sale").GetProperty("id").GetGuid());
        await using(var check=f.Db()){Assert.Equal(1,await check.SaleReturns.CountAsync(r=>r.CompanyId==f.Company.Id));Assert.False(await check.CashLedgerMovements.AnyAsync(m=>m.CompanyId==f.Company.Id&&m.Kind==CashLedgerMovementKind.SaleReturnRefund));Assert.Equal(2,await check.FiscalDocuments.CountAsync(d=>d.CompanyId==f.Company.Id));}
        Assert.Equal(1,f.Handler.CreditNoteRequests);
        await using(var foreign=await Fixture.CreateAsync()){var other=await foreign.SellAsync(false,false,1m);using var denied=await f.Client.GetAsync($"/api/admin/receipts/sales/{other}/document");Assert.Equal(HttpStatusCode.NotFound,denied.StatusCode);using var deniedHtml=await f.Client.GetAsync($"/api/admin/receipts/sales/{other}/copy.html");Assert.Equal(HttpStatusCode.NotFound,deniedHtml.StatusCode);using var branch=await f.Client.GetAsync($"/api/admin/receipts?branchId={foreign.Branch.Id}");Assert.Equal(HttpStatusCode.NotFound,branch.StatusCode);}
        await using(var db=f.Db()){var permission=await db.Permissions.SingleAsync(p=>p.Code==PlatformPermissionCatalog.OrganizationManage);await db.RolePermissions.Where(p=>p.RoleId==f.Role.Id&&p.PermissionId==permission.Id).ExecuteDeleteAsync();}
        using(var denied=await f.Client.GetAsync("/api/admin/receipts"))Assert.Equal(HttpStatusCode.Forbidden,denied.StatusCode);
        using(var deniedPdf=await f.Client.GetAsync($"/api/admin/receipts/sales/{invoice}/copy.pdf"))Assert.Equal(HttpStatusCode.Forbidden,deniedPdf.StatusCode);
    }
    private static async Task<JsonElement> Ok(HttpResponseMessage response,HttpStatusCode expected=HttpStatusCode.OK)
    {using(response){var body=await response.Content.ReadAsStringAsync();Assert.True(response.StatusCode==expected,$"Expected {(int)expected}, got {(int)response.StatusCode}: {body}");using var json=JsonDocument.Parse(body);return json.RootElement.Clone();}}

    private sealed class Fixture : IAsyncDisposable
    {
        public required DbContextOptions<PlatformAccessDbContext> Options;public required Company Company;public required Branch Branch;public required UserIdentity User;public required Role Role;public required CatalogProduct Product;public required PriceList List;public required CustomerAccount Customer;public required HttpClient Client;public required Factory Host;public required string TemporaryDirectory;public required FakeArcaHandler Handler;
        public PlatformAccessDbContext Db()=>new(Options);
        public static async Task<Fixture> CreateAsync(bool weight=false)
        {
            var cs=Environment.GetEnvironmentVariable("CARNICERIAS_VISUAL_CONNECTION_STRING")!;var target=new NpgsqlConnectionStringBuilder(cs);Assert.Equal("127.0.0.1",target.Host);Assert.Equal(55433,target.Port);Assert.Equal("carnicerias_test_visual",target.Database);
            var options=new DbContextOptionsBuilder<PlatformAccessDbContext>().UseNpgsql(cs).Options;var suffix=Guid.NewGuid().ToString("N")[..10];
            var company=new Company("Returns fixture "+suffix,"RET-"+suffix);var branch=new Branch(company.Id,"Sucursal returns");var role=new Role("ret-"+suffix,"Returns tester");var password="RET-"+Guid.NewGuid().ToString("N")+"!";
            var user=UserIdentity.CreateForCompany(company.Id,"ret-"+suffix,"ret-"+suffix+"@example.invalid",new Argon2idPasswordHasher().Hash(password));var credential=PosTerminalCredential.Issue();var terminal=new PosTerminal(company.Id,branch.Id,"Caja returns");terminal.AssignCredentialHash(credential.Hash);
            var category=new ProductCategory(company.Id,"Prueba returns");var product=new CatalogProduct(company.Id,category.Id,"RET-"+suffix,"Producto de devolución",weight?"kg":"u",weight?ProductSaleMode.Weight:ProductSaleMode.Unit,null);var list=new PriceList(company.Id,"Lista returns");var customer=new CustomerAccount(company.Id,"RET-C","Cliente ficticio returns");customer.EnableCredit();
            await using(var db=new PlatformAccessDbContext(options))
            {
                Assert.Empty(await db.Database.GetPendingMigrationsAsync());var permissions=await db.Permissions.Where(p=>p.Code==PlatformPermissionCatalog.PosSalesReturn||p.Code==PlatformPermissionCatalog.PosAccountCorrect||p.Code==PlatformPermissionCatalog.PosAccountCharge||p.Code==PlatformPermissionCatalog.OrganizationManage||p.Code==PlatformPermissionCatalog.UsersManage).Select(p=>p.Id).ToArrayAsync();Assert.Equal(5,permissions.Length);
                var balance=new BranchInventoryBalance(company.Id,branch.Id,product.Id);balance.SetQuantities(10,0);
                db.AddRange(company,branch,role,user,terminal,category,product,list,customer,balance,new UserAssignment(user.Id,role.Id,company.Id),new BranchPriceList(company.Id,branch.Id,list.Id),new ProductPrice(company.Id,list.Id,product.Id,121m,DateTimeOffset.UtcNow.AddMinutes(-1),user.Id),new ProductTaxRule(company.Id,product.Id,SaleTaxTreatment.Taxed,21m,user.Id,DateTimeOffset.UtcNow.AddMinutes(-1)),new InventoryMovement(company.Id,branch.Id,product.Id,user.Id,Guid.NewGuid(),InventoryMovementKind.OpeningBalance,10,"Fixture returns",DateTimeOffset.UtcNow));db.RolePermissions.AddRange(permissions.Select(p=>new RoleCapability(role.Id,p)));await db.SaveChangesAsync();
            }
            var dir=Path.Combine(Path.GetTempPath(),"carnicerias-returns-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);using(var key=RSA.Create(2048)){using var cert=new CertificateRequest("CN=ReturnsFixture",key,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1).CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddDays(1));await File.WriteAllBytesAsync(Path.Combine(dir,"fixture.pfx"),cert.Export(X509ContentType.Pkcs12));}
            var handler=new FakeArcaHandler();var host=new Factory(cs,company.Id,dir,handler);var client=host.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("https://localhost"),HandleCookies=false});
            var fixture=new Fixture{Options=options,Company=company,Branch=branch,User=user,Role=role,Product=product,List=list,Customer=customer,Client=client,Host=host,TemporaryDirectory=dir,Handler=handler};
            try{client.DefaultRequestHeaders.Add("X-Pos-Terminal-Credential",credential.Token);using var login=await client.PostAsJsonAsync("/api/sessions",new{companyCode=company.Code,credential=user.Username,password});Assert.Equal(HttpStatusCode.OK,login.StatusCode);client.DefaultRequestHeaders.Add("Cookie",Assert.Single(login.Headers.GetValues("Set-Cookie")).Split(';',2)[0]);await Ok(await client.PutAsJsonAsync("/api/sessions/current/context",new{companyId=company.Id,branchId=branch.Id}));await Ok(await client.PostAsJsonAsync("/api/cashier-shifts",new{openingCash=1000m}),HttpStatusCode.Created);return fixture;}
            catch{await fixture.DisposeAsync();throw;}
        }
        public async Task<Guid> SellAsync(bool fiscal,bool account,decimal quantity=2m,decimal credit=0,Guid? pieceId=null,bool repeatedCash=false)
        {
            var draft=await Ok(await Client.PutAsJsonAsync("/api/sales/draft",new{priceListId=List.Id,lines=new[]{new{productId=Product.Id,quantity,inventoryPieceId=pieceId}}}));var total=quantity*121m;
            var sale=await Ok(await Client.PostAsJsonAsync($"/api/sales/drafts/{draft.GetProperty("id").GetGuid()}/confirmation",new{payments=account||credit==total?Array.Empty<object>():new object[]{new{method="cash",amount=total/2},new{method=repeatedCash?"cash":"transfer",amount=total/2}},customerId=account||credit>0?(Guid?)Customer.Id:null,accountChargeAmount=account?total:0,accountChargeConfirmed=account,creditAppliedAmount=credit,documentType=fiscal?"electronicInvoice":"nonFiscalTicket",recipientTaxStatus="finalConsumer"}),HttpStatusCode.Created);return sale.GetProperty("id").GetGuid();
        }
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();await Host.DisposeAsync();await RemoveAsync(Options,Company.Id,User.Id,Role.Id);
            var full=Path.GetFullPath(TemporaryDirectory);if(full.StartsWith(Path.GetFullPath(Path.GetTempPath()),StringComparison.OrdinalIgnoreCase)&&Path.GetFileName(full).StartsWith("carnicerias-returns-",StringComparison.Ordinal))Directory.Delete(full,true);
        }
        public static async Task RemoveAsync(DbContextOptions<PlatformAccessDbContext> options,Guid company,Guid user,Guid role)
        {
            await using var db=new PlatformAccessDbContext(options);await using var tx=await db.Database.BeginTransactionAsync();
            var returns=db.SaleReturns.Where(r=>r.CompanyId==company).Select(r=>r.Id);var fiscals=db.FiscalDocuments.Where(r=>r.CompanyId==company).Select(r=>r.Id);var sales=db.ConfirmedSales.Where(r=>r.CompanyId==company).Select(r=>r.Id);
            await db.Sessions.Where(r=>r.UserId==user).ExecuteDeleteAsync();await db.FiscalDocumentVatLines.Where(r=>fiscals.Contains(r.FiscalDocumentId)).ExecuteDeleteAsync();await db.FiscalDocumentSnapshots.Where(r=>fiscals.Contains(r.FiscalDocumentId)).ExecuteDeleteAsync();await db.FiscalDocuments.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();
            await db.CustomerSaleReturnCredits.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.SaleReturnRefunds.Where(r=>returns.Contains(r.SaleReturnId)).ExecuteDeleteAsync();await db.SaleReturnLines.Where(r=>returns.Contains(r.SaleReturnId)).ExecuteDeleteAsync();await db.SaleReturns.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();
            await db.CashLedgerMovements.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.CustomerCollectionCorrections.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.CustomerCollectionPayments.Where(r=>db.CustomerCollectionReceipts.Any(receipt=>receipt.Id==r.ReceiptId&&receipt.CompanyId==company)).ExecuteDeleteAsync();await db.CustomerCollectionAllocations.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.CustomerCollectionReceipts.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.CustomerCreditApplications.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.CustomerSaleCharges.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();
            await db.SalePayments.Where(r=>sales.Contains(r.SaleId)).ExecuteDeleteAsync();await db.ConfirmedSaleLines.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.ConfirmedSales.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.Set<SaleDraftLine>().Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.InventoryPieceStateEvents.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.SaleDrafts.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();
            await db.InventoryPieces.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.BarcodeProfiles.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.InventoryMovements.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.CashierShifts.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.BranchInventoryBalances.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.ProductTaxRules.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.ProductPrices.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.BranchPriceLists.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.CatalogProducts.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.ProductCategories.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.PriceLists.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.CustomerAccounts.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();
            await db.UserAssignments.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.RolePermissions.Where(r=>r.RoleId==role).ExecuteDeleteAsync();await db.PosTerminals.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.Users.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.Branches.Where(r=>r.CompanyId==company).ExecuteDeleteAsync();await db.Roles.Where(r=>r.Id==role).ExecuteDeleteAsync();await db.Companies.Where(r=>r.Id==company).ExecuteDeleteAsync();await tx.CommitAsync();

        }
    }
    private sealed class Factory(string connection,Guid company,string directory,FakeArcaHandler handler):WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");builder.ConfigureLogging(l=>l.ClearProviders());builder.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?>{{"ConnectionStrings:PlatformAccess",connection},{"ARCA_HOMO_COMPANY_ID",company.ToString()},{"ARCA_HOMO_CUIT","20164755100"},{"ARCA_HOMO_POINT_OF_SALE","99990"},{"ARCA_HOMO_ISSUER_NAME","Returns fixture"},{"ARCA_HOMO_ISSUER_ADDRESS","Calle de Prueba 100"},{"ARCA_HOMO_ISSUER_ACTIVITY_START_DATE","2020-01-01"},{"ARCA_HOMO_PFX_PATH",Path.Combine(directory,"fixture.pfx")},{"ARCA_HOMO_PFX_PASSWORD",null},{"ARCA_WSAA_CACHE_DIRECTORY",Path.Combine(directory,"tickets")}}));
            builder.ConfigureTestServices(s=>{s.RemoveAll<PlatformAccessDbContext>();s.RemoveAll<DbContextOptions<PlatformAccessDbContext>>();s.AddDbContext<PlatformAccessDbContext>(o=>o.UseNpgsql(connection));s.RemoveAll<ArcaWsaaClient>();s.AddSingleton(new ArcaWsaaClient(new HttpClient(handler),TimeProvider.System));s.RemoveAll<ArcaWsfeClient>();s.AddSingleton(new ArcaWsfeClient(new HttpClient(handler)));s.RemoveAll<MercadoPagoSaleRefundClient>();s.AddSingleton(new MercadoPagoSaleRefundClient(new HttpClient(handler)));});
        }
    }
    private sealed class FakeArcaHandler:HttpMessageHandler
    {
        private readonly Dictionary<int,long> _numbers=[];public int CreditNoteRequests {get;private set;} public string LastCreditNote {get;private set;}="";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellationToken)
        {
            Assert.Contains("homo",request.RequestUri!.Host);var body=await request.Content!.ReadAsStringAsync(cancellationToken);var xml=XDocument.Parse(body);string response;
            if(body.Contains("loginCms",StringComparison.Ordinal))response=new XElement("loginCmsResponse",new XElement("loginCmsReturn",new XElement("loginTicketResponse",new XElement("header",new XElement("expirationTime",DateTimeOffset.UtcNow.AddHours(1).ToString("O"))),new XElement("credentials",new XElement("token","fixture-token"),new XElement("sign","fixture-sign"))).ToString(SaveOptions.DisableFormatting))).ToString();
            else
            {
                var point=int.Parse(xml.Descendants().First(e=>e.Name.LocalName=="PtoVta").Value,System.Globalization.CultureInfo.InvariantCulture);var type=int.Parse(xml.Descendants().First(e=>e.Name.LocalName=="CbteTipo").Value,System.Globalization.CultureInfo.InvariantCulture);
                if(body.Contains("FECompUltimoAutorizado",StringComparison.Ordinal))response=$"<FECompUltimoAutorizadoResult><PtoVta>{point}</PtoVta><CbteTipo>{type}</CbteTipo><CbteNro>{_numbers.GetValueOrDefault(type)}</CbteNro></FECompUltimoAutorizadoResult>";
                else{Assert.Contains("FECAESolicitar",body);var number=long.Parse(xml.Descendants().First(e=>e.Name.LocalName=="CbteDesde").Value,System.Globalization.CultureInfo.InvariantCulture);_numbers[type]=number;if(type is 3 or 8){CreditNoteRequests++;LastCreditNote=body;}response=$"<FECAESolicitarResult><FeCabResp><PtoVta>{point}</PtoVta><CbteTipo>{type}</CbteTipo><CantReg>1</CantReg></FeCabResp><FeDetResp><FECAEDetResponse><CbteDesde>{number}</CbteDesde><CbteHasta>{number}</CbteHasta><Resultado>A</Resultado><CAE>12345678901234</CAE><CAEFchVto>{DateTime.UtcNow.AddDays(10):yyyyMMdd}</CAEFchVto></FECAEDetResponse></FeDetResp></FECAESolicitarResult>";}
            }
            return new(HttpStatusCode.OK){Content=new StringContent("<soap:Envelope xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\"><soap:Body>"+response+"</soap:Body></soap:Envelope>",Encoding.UTF8,"text/xml")};
        }
    }
}
public sealed class ReturnsApprovedVisualWriteFactAttribute:FactAttribute
{
    public ReturnsApprovedVisualWriteFactAttribute(){if(Environment.GetEnvironmentVariable("CARNICERIAS_RETURNS_WRITES_APPROVED")!="RETURNS_APPROVED"||string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CARNICERIAS_VISUAL_CONNECTION_STRING")))Skip="Requires isolated return fixtures in the authorized existing visual database.";}
}
