using System.Text.Json;
using Carnicerias.Api.History;
using Xunit;
namespace Carnicerias.IntegrationTests;
public sealed class StoredReceiptCopyTests
{
    [Theory]
    [InlineData("KG")]
    [InlineData("kilo")]
    [InlineData("l")]
    public void KeepsFractionalQuantityAndEscapesCustomerText(string unit)
    {
        var root=JsonSerializer.SerializeToElement(new { branch="La Rústica",terminal="Caja 1",cashier="demo",fiscal=(object?)null,sale=new { id=Guid.NewGuid(),total=45m,confirmedAtUtc="2026-12-09T15:00:00Z",customerName="<script>cliente</script>",customerCode="DEMO001",lines=new[]{new{code="00001",name="<img src=x> {{TOTAL}}",unit,quantity=.45m,unitPrice=100m,lineTotal=45m}},payments=Array.Empty<object>() }});
        var html=StoredReceiptCopy.Html(root,null);
        Assert.Contains("0,45 "+unit,html);
        Assert.Contains("&lt;script&gt;cliente&lt;/script&gt;",html);
        Assert.Contains("&lt;img src=x&gt; {{TOTAL}}",html);
        Assert.DoesNotContain("<script>cliente</script>",html);
        Assert.DoesNotContain(root.GetProperty("sale").GetProperty("id").GetString()!,html);
        Assert.DoesNotContain(root.GetProperty("sale").GetProperty("id").GetString()!,StoredReceiptCopy.FileName(root));
    }
    [Fact]
    public void NonFiscalCopyKeepsCapturedUnitPriceAndDiscountSeparate()
    {
        foreach(var item in new[]{(Quantity:1m,Price:100m,Line:100m,Total:90m,Discount:10m,Net:90m,Expected:"100,00"),(Quantity:.001m,Price:1999m,Line:2m,Total:2m,Discount:0m,Net:2m,Expected:"1.999,00")})
        {
            var root=JsonSerializer.SerializeToElement(new{branch="La Rústica",terminal="Caja 1",cashier="demo",fiscal=(object?)null,sale=new{id=Guid.NewGuid(),documentType="nonFiscalTicket",total=item.Total,discountAmount=item.Discount,confirmedAtUtc="2026-12-09T15:00:00Z",lines=new[]{new{code="1",name="Artículo",unit="kg",quantity=item.Quantity,unitPrice=item.Price,lineTotal=item.Line,netAfterDiscount=item.Net}},payments=Array.Empty<object>()}});
            var html=StoredReceiptCopy.Html(root,null);
            Assert.Contains("× $ "+item.Expected,html);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    [InlineData(3)]
    [InlineData(8)]
    public void KeepsFiscalSnapshotsAndCustomerFieldsForInvoicesAndCreditNotes(int voucher)
    {
        var note=voucher is 3 or 8;
        var root=JsonSerializer.SerializeToElement(new { branch="La Rústica",terminal="Caja 1",cashier="demo",creditNote=note?(object)new{returnId=Guid.NewGuid(),number=52,reason="Devolución de prueba",originalPointOfSale=99,originalNumber=30,originalIssueDate="2026-12-08"}:null,
            sale=new{id=Guid.NewGuid(),documentType="electronicInvoice",total=231.5m,recipientLocality="Córdoba",recipientProvince="Córdoba",fiscalCustomerCode="DEMO001",lines=new[]{new{code="1",name="Artículo A",unit="kg",quantity=1m,unitPrice=121m,lineTotal=121m,netAfterDiscount=121m,taxableBase=100m,taxAmount=21m,taxRatePercent=21m,taxTreatment="taxed",pieceCount=3},new{code="2",name="Artículo B",unit="u",quantity=1m,unitPrice=110.5m,lineTotal=110.5m,netAfterDiscount=110.5m,taxableBase=100m,taxAmount=10.5m,taxRatePercent=10.5m,taxTreatment="taxed",pieceCount=1}},payments=Array.Empty<object>()},
            fiscal=new{voucherType=voucher,pointOfSale=99,number=2,issuerName="La Rústica",issuerCuit="20164755100",issuerAddress="Calle de prueba",issueDate="2026-12-09",cae="86491146776380",caeExpiry="2026-12-19",receiverTaxStatus="finalConsumer",receiverDocumentType=99,receiverDocumentNumber=0,vatBreakdown=new[]{new{ratePercent=21m,taxableBase=100m,taxAmount=21m},new{ratePercent=10.5m,taxableBase=100m,taxAmount=10.5m}}}});
        var html=StoredReceiptCopy.Html(root,null);
        Assert.Contains("Piezas físicas: 3",html);Assert.Contains("Localidad / provincia",html);Assert.Contains("DEMO001",html);Assert.Contains("86491146776380",html);Assert.Contains("231,50",html);Assert.Contains("09/12/2026",html);
        Assert.Contains("<td class=\"badge\">"+(voucher is 1 or 3?"A":"B")+"<small class=\"voucher-code\">Codigo "+voucher.ToString("00",System.Globalization.CultureInfo.InvariantCulture)+"</small></td>",html);
        if(voucher is 6 or 8){Assert.Contains("IVA contenido</td><td class=\"numeric\">$ 31,50",html);}else{Assert.Contains("<td class=\"numeric\">100,00</td>",html);}
        if(note)Assert.Contains("00099-00000030",html);
    }

    [Fact]
    public async Task TicketCopyUsesTheSaleTicketLayoutAndPaperWidth()
    {
        var root=JsonSerializer.SerializeToElement(new{branch="La Rústica",terminal="Caja 1",cashier="demo",fiscal=(object?)null,sale=new{id=Guid.NewGuid(),documentType="nonFiscalTicket",total=121m,confirmedAtUtc="2026-12-09T15:00:00Z",lines=new[]{new{code="1",name="Artículo",unit="kg",quantity=1m,unitPrice=121m,lineTotal=121m}},payments=Array.Empty<object>()}});
        var html=StoredReceiptCopy.Html(root,null);
        Assert.Contains("receipt-format",html);Assert.Contains("80.01mm 297.18mm",html);Assert.Contains("font: 10pt Arial",html);Assert.Contains("border-bottom: 1px dashed #aaa",html);Assert.Contains("Pagos y saldo a cuenta",html);Assert.DoesNotContain("class=\"heading\"",html);
        var pdf=await StoredReceiptCopy.PdfAsync(html);Assert.Equal("%PDF",System.Text.Encoding.ASCII.GetString(pdf,0,4));
        Assert.Matches(@"/MediaBox\s*\[0 0 226\.8 842\.4\]",System.Text.Encoding.Latin1.GetString(pdf));
    }

}
