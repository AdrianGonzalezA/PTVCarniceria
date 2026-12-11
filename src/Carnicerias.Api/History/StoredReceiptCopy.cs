using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Carnicerias.Api.Contracts;
using PeachPDF;
using QRCoder;
namespace Carnicerias.Api.History;

public static partial class StoredReceiptCopy
{
    private static readonly JsonElement EmptyArray=JsonSerializer.SerializeToElement(Array.Empty<int>());
    private static readonly CultureInfo Argentine = CultureInfo.GetCultureInfo("es-AR");
    public static async Task<byte[]> PdfAsync(string html)
    {
        var ticket = html.Contains("<meta name=\"receipt-format\" content=\"ticket\">", StringComparison.Ordinal);
        var config = ticket ? new PdfGenerateConfig { PageSize=PageSize.Undefined, ManualPageWidth=226.8, ManualPageHeight=842.4 } : new PdfGenerateConfig { PageSize=PageSize.A4, PageOrientation=PageOrientation.Portrait };
        var document = await new PdfGenerator().GeneratePdf(html, config);
        using var stream = new MemoryStream(); document.Save(stream); return stream.ToArray();
    }
    public static string FileName(JsonElement root)
    {
        if(Get(root,"internalNote").ValueKind==JsonValueKind.Object)return $"nota-credito-no-fiscal-{N(Get(root,"internalNote"),"number"):000000}-copia.pdf";
        var fiscal=Get(root,"fiscal");var note=Get(root,"creditNote").ValueKind==JsonValueKind.Object;
        return fiscal.ValueKind==JsonValueKind.Object?$"{(note?"nota-credito":"comprobante")}-{N(fiscal,"pointOfSale"):00000}-{N(fiscal,"number"):00000000}-copia.pdf":"ticket-copia.pdf";
    }
    public static string Html(JsonElement root, CompanyBrandingResponse? branding)
    {
        var sale=Get(root,"sale");var fiscal=Get(root,"fiscal");var note=Get(root,"creditNote");var hasFiscal=fiscal.ValueKind==JsonValueKind.Object;var isNote=note.ValueKind==JsonValueKind.Object;var voucher=N(fiscal,"voucherType");var isA=voucher is 1 or 3;var invoice=hasFiscal&&S(sale,"documentType")=="electronicInvoice";var letter=isA?"A":"B";
        if (!invoice && !isNote) return TicketHtml(root, branding);
        var title=hasFiscal?(isNote?"NOTA DE CRÉDITO ":S(sale,"documentType")=="fiscalTicket"?"TICKET FISCAL ":"FACTURA ")+letter:"TICKET NO FISCAL";
        var number=hasFiscal?$"{N(fiscal,"pointOfSale"):00000}-{N(fiscal,"number"):00000000}":"";
        var issuer=hasFiscal?S(fiscal,"issuerName"):branding?.DisplayName??S(root,"branch");
        var logo=branding?.PrintLogoDataUrl;
        if(logo is not null&&(!logo.StartsWith("data:image/png;base64,",StringComparison.Ordinal)||logo.Length>1398126))logo=null;
        var html=new StringBuilder("""
            <!doctype html><html lang="es-AR"><head><meta charset="utf-8">
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src data:; style-src 'unsafe-inline'">
            <title>Copia del comprobante</title><style>
            @page{size:A4;margin:12mm}body{font:12px Arial,sans-serif;color:#192a28;margin:20px;background:#fff}
            h1{font-size:25px;margin:0 0 6px;color:#285e4c}h2{font-size:19px;margin:0 0 8px}p{margin:5px 0}
            table{border-collapse:collapse;width:100%}td,th{padding:7px;text-align:left;vertical-align:top}
            .heading>tbody>tr>td{border:1px solid #afc2ba}.badge{font-size:26px;font-weight:bold;text-align:center;width:50px}.badge .voucher-code{font-size:9px;font-weight:normal;color:inherit;white-space:nowrap;margin:2px 0 0}
            .copy{text-align:center;border:1px solid #78918b;padding:8px;margin:0 0 10px;font-weight:bold}
            .environment{text-align:right;font-size:10px;color:#275c4b}.customer{background:#eaf0ed;border:1px solid #afc2ba;padding:12px;margin:12px 0}
            .lines th{background:#285e4c;color:white}.lines td{border-bottom:1px solid #afc2ba}.numeric{text-align:right;white-space:nowrap}
            thead{display:table-header-group}tr{page-break-inside:avoid}small{display:block;color:#526861;margin-top:3px}.total{font-size:20px;font-weight:bold;background:#eaf0ed}
            .summary{margin-top:15px;page-break-inside:avoid}.summary td{border-bottom:1px solid #ddd}.authorization{margin-top:18px;page-break-inside:avoid}.footer{border-top:1px solid #afc2ba;margin-top:14px;padding-top:8px;font-size:10px}
            @media screen{body{max-width:850px;margin:18px auto;padding:18px}}@media print{body{margin:0;padding:0}}
            </style></head><body><div class="copy">REIMPRESIÓN · COPIA</div>
            """);
        if(hasFiscal)html.Append("<p class=\"environment\">HOMOLOGACIÓN ARCA · SIN VALIDEZ FISCAL</p>");
        html.Append("<table class=\"heading\"><tbody><tr><td style=\"width:48%\"><table><tr><td><h1>").Append(E(issuer)).Append("</h1><strong>").Append(E(S(root,"branch"))).Append("</strong></td><td style=\"width:96px\">");
        if(logo is not null)html.Append("<img alt=\"Logo de la empresa\" style=\"width:90px;height:90px;object-fit:contain\" src=\"").Append(E(logo)).Append("\">");
        html.Append("</td></tr></table><p>").Append(E(hasFiscal?S(fiscal,"issuerAddress"):branding?.Address??"")).Append("</p>");
        if(hasFiscal)html.Append("<p>IVA: Responsable Inscripto</p><p>CUIT: ").Append(E(S(fiscal,"issuerCuit"))).Append("</p><p>IIBB: ").Append(E(S(fiscal,"issuerIibb","NR"))).Append(" · Inicio: ").Append(Date(S(fiscal,"issuerActivityStartDate"))).Append("</p>");
        html.Append("</td><td class=\"badge\">").Append(hasFiscal?letter+"<small class=\"voucher-code\">Codigo "+voucher.ToString("00",CultureInfo.InvariantCulture)+"</small>":"").Append("</td><td><h2>").Append(E(title)).Append("</h2>").Append(hasFiscal?"<p><strong>Nº "+E(number)+"</strong></p>":"").Append("<p>Fecha: ").Append(hasFiscal?Date(S(fiscal,"issueDate")):Instant(S(sale,"confirmedAtUtc"))).Append("</p><p>COPIA / REIMPRESIÓN · Moneda: ARS</p>");
        html.Append("</td></tr></tbody></table><section class=\"customer\"><strong>Cliente: ").Append(E(hasFiscal?S(fiscal,"receiverName","Consumidor final"):S(sale,"customerName","Consumidor final"))).Append("</strong>");
        if(hasFiscal)html.Append("<p>Domicilio: ").Append(E(S(fiscal,"receiverAddress","NR"))).Append("</p><p>Condición IVA: ").Append(E(TaxStatus(S(fiscal,"receiverTaxStatus")))).Append(" · Documento: ").Append(N(fiscal,"receiverDocumentNumber").ToString("0",CultureInfo.InvariantCulture)).Append("</p>");
        if(!string.IsNullOrWhiteSpace(S(sale,"recipientLocality"))||!string.IsNullOrWhiteSpace(S(sale,"recipientProvince")))html.Append("<p>Localidad / provincia: ").Append(E(S(sale,"recipientLocality"))).Append(" · ").Append(E(S(sale,"recipientProvince"))).Append("</p>");
        if(!string.IsNullOrWhiteSpace(S(sale,"fiscalCustomerCode")))html.Append("<p>Cliente Nº ").Append(E(S(sale,"fiscalCustomerCode"))).Append("</p>");
        html.Append("</section>");
        if(isNote)html.Append("<p>Comprobante asociado: FACTURA ").Append(letter).Append(' ').Append(N(note,"originalPointOfSale").ToString("00000",CultureInfo.InvariantCulture)).Append('-').Append(N(note,"originalNumber").ToString("00000000",CultureInfo.InvariantCulture)).Append(" · ").Append(Date(S(note,"originalIssueDate"))).Append("</p><p>Motivo: ").Append(E(S(note,"reason"))).Append("</p><p>La nota de crédito no acredita el reintegro del dinero. Devolución ").Append(N(note,"number").ToString("0",CultureInfo.InvariantCulture)).Append(".</p>");
        if(!string.IsNullOrWhiteSpace(S(sale,"purchaseOrderNumber")))html.Append("<p>Pedido / OC: ").Append(E(S(sale,"purchaseOrderNumber"))).Append("</p>");
        html.Append("<table class=\"lines\"><thead><tr><th>Código</th><th>Descripción</th><th>Cantidad</th><th>Impuesto</th><th>Precio unit.</th><th>Importe</th></tr></thead><tbody>");
        foreach(var line in Rows(sale,"lines"))
        {
            var quantity=N(line,"quantity");if(quantity<=0)throw new InvalidDataException("Invalid stored quantity");
            var final=Get(line,"netAfterDiscount").ValueKind==JsonValueKind.Number?N(line,"netAfterDiscount"):N(line,"lineTotal");var amount=!invoice?N(line,"lineTotal"):isA&&S(line,"taxTreatment")=="taxed"?N(line,"taxableBase"):final;var unitPrice=invoice?amount/quantity:N(line,"unitPrice");
            html.Append("<tr><td>").Append(E(S(line,"code"))).Append("</td><td>").Append(E(S(line,"name")));
            if(!string.IsNullOrEmpty(S(line,"pieceIdentifier")))html.Append("<small>Pieza ").Append(E(S(line,"pieceIdentifier"))).Append("</small>");
            if(Get(line,"pieceCount").ValueKind==JsonValueKind.Number)html.Append("<small>Piezas físicas: ").Append(N(line,"pieceCount").ToString("0",CultureInfo.InvariantCulture)).Append("</small>");
            html.Append("</td><td class=\"numeric\">").Append(quantity.ToString(S(line,"unit")=="kg"?"N3":"#,0.###",Argentine)).Append(' ').Append(E(S(line,"unit"))).Append("</td><td class=\"numeric\">").Append(E(TaxLabel(line))).Append("</td><td class=\"numeric\">").Append(Money(unitPrice)).Append("</td><td class=\"numeric\">").Append(Money(amount)).Append("</td></tr>");
        }
        html.Append("</tbody></table><p>").Append(isA?"Precios netos sin IVA":"Precios finales con IVA incluido").Append("</p>");
        if(N(sale,"discountAmount")>0)html.Append(invoice?"<p>Descuento global incluido: $ ":"<p>Descuento global: $ ").Append(Money(N(sale,"discountAmount"))).Append(" · ").Append(E(S(sale,"discountReason"))).Append("</p>");
        html.Append("<table class=\"summary\"><tbody>");
        if(hasFiscal)
        {
            foreach(var tax in Rows(fiscal,"vatBreakdown"))Summary(html,"Neto gravado · IVA "+N(tax,"ratePercent").ToString("0.##",Argentine)+" %",N(tax,"taxableBase"));
            foreach(var tax in Rows(fiscal,"vatBreakdown"))Summary(html,(isA?"IVA ":"IVA incluido ")+N(tax,"ratePercent").ToString("0.##",Argentine)+" %",N(tax,"taxAmount"));
            if(N(fiscal,"exemptAmount")>0)Summary(html,"Exento",N(fiscal,"exemptAmount"));if(N(fiscal,"notTaxedAmount")>0)Summary(html,"No gravado",N(fiscal,"notTaxedAmount"));
            if(!isA){var contained=0m;foreach(var tax in Rows(fiscal,"vatBreakdown"))contained+=N(tax,"taxAmount");Summary(html,"IVA contenido",contained);html.Append("<tr><td colspan=\"2\">Desglose informativo del precio final · Régimen de Transparencia Fiscal al Consumidor (Ley 27.743). Otros impuestos nacionales indirectos: $ 0,00.</td></tr>");}
        }
        html.Append("<tr class=\"total\"><td>TOTAL ARS</td><td class=\"numeric\">$ ").Append(Money(N(sale,"total"))).Append("</td></tr></tbody></table>");
        if(!isNote){html.Append("<table><tbody>");foreach(var payment in Rows(sale,"payments"))Summary(html,Payment(S(payment,"method")),N(payment,"appliedAmount"));if(N(sale,"accountChargeAmount")>0)Summary(html,"Cuenta corriente",N(sale,"accountChargeAmount"));if(N(sale,"creditAppliedAmount")>0)Summary(html,"Saldo a favor aplicado",N(sale,"creditAppliedAmount"));if(N(sale,"changeAmount")>0)Summary(html,"Vuelto",N(sale,"changeAmount"));html.Append("</tbody></table>");}
        if(hasFiscal)
        {
            using var generator=new QRCodeGenerator();using var data=generator.CreateQrCode(QrUrl(fiscal,N(sale,"total")),QRCodeGenerator.ECCLevel.M);using var qr=new PngByteQRCode(data);var image=Convert.ToBase64String(qr.GetGraphic(4));
            html.Append("<table class=\"authorization\"><tr><td style=\"width:115px\"><img style=\"width:110px;height:110px\" alt=\"QR de ARCA\" src=\"data:image/png;base64,").Append(image).Append("\"></td><td><strong>CAE: ").Append(E(S(fiscal,"cae"))).Append("</strong><p>Vencimiento CAE: ").Append(Date(S(fiscal,"caeExpiry"))).Append("</p><strong>HOMOLOGACIÓN · SIN VALIDEZ FISCAL</strong></td></tr></table>");
            if(isA&&S(fiscal,"receiverTaxStatus")=="smallTaxpayer")html.Append("<p>El crédito fiscal discriminado en el presente comprobante, sólo podrá ser computado a efectos del Régimen de Sostenimiento e Inclusión Fiscal para Pequeños Contribuyentes de la Ley Nº 27.618.</p>");
        }
        html.Append("<p class=\"footer\">").Append(E(S(root,"terminal"))).Append(" · Cajero: ").Append(E(S(root,"cashier"))).Append("<br>La copia conserva los datos guardados; no genera otra venta, autorización fiscal ni reintegro.</p></body></html>");return html.ToString();
    }

    private static readonly Lazy<string> SaleTicketTemplate = new(() =>
    {
        using var stream=typeof(StoredReceiptCopy).Assembly.GetManifestResourceStream("Carnicerias.Api.SaleTicketTemplate")
            ?? throw new InvalidOperationException("Missing sale ticket template");
        using var json=JsonDocument.Parse(stream);
        return json.RootElement.GetProperty("html").GetString()!;
    });
    [GeneratedRegex(@"\{\{([A-Z_]+)\}\}", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex TicketTokens();
    private static string TicketHtml(JsonElement root, CompanyBrandingResponse? branding)
    {
        var sale=Get(root,"sale");var fiscal=Get(root,"fiscal");var hasFiscal=fiscal.ValueKind==JsonValueKind.Object;
        var rows=new StringBuilder();
        foreach(var line in Rows(sale,"lines"))
        {
            var quantity=N(line,"quantity");if(quantity<=0)throw new InvalidDataException("Invalid stored quantity");
            rows.Append("<tr><td>").Append(E(S(line,"name"))).Append("<small>").Append(E(S(line,"code")));
            if(!string.IsNullOrEmpty(S(line,"pieceIdentifier")))rows.Append(" · Pieza ").Append(E(S(line,"pieceIdentifier")));
            if(Get(line,"pieceCount").ValueKind==JsonValueKind.Number)rows.Append(" · ").Append(N(line,"pieceCount").ToString("0",CultureInfo.InvariantCulture)).Append(N(line,"pieceCount")==1?" pieza físicas":" piezas físicas");
            rows.Append(" · ").Append(quantity.ToString(S(line,"unit")=="kg"?"N3":"#,0.###",Argentine)).Append(' ').Append(E(S(line,"unit"))).Append(" × $ ").Append(Money(N(line,"unitPrice"))).Append("</small></td><td>$ ").Append(Money(N(line,"lineTotal"))).Append("</td></tr>");
        }
        string PaymentRow(string label,decimal value)=>"<tr><td>"+E(label)+"</td><td>$ "+Money(value)+"</td></tr>";
        string OptionalRow(string label,decimal value)=>value>0?PaymentRow(label,value):"";
        var payments=new StringBuilder();foreach(var payment in Rows(sale,"payments"))payments.Append(PaymentRow(Payment(S(payment,"method")),N(payment,"appliedAmount")));
        var company=new StringBuilder();
        if(branding is not null)
        {
            company.Append("<section class=\"receipt-company\" style=\"text-align:center;margin-bottom:4mm\">");
            var logo=branding.PrintLogoDataUrl;
            if(logo is not null&&logo.StartsWith("data:image/png;base64,",StringComparison.Ordinal)&&logo.Length<=1398126)
                company.Append("<img src=\"").Append(E(logo)).Append("\" alt=\"\" style=\"max-width:50mm;max-height:28mm;object-fit:contain\" />");
            company.Append("<div style=\"font-size:13pt;font-weight:bold\">").Append(E(branding.DisplayName)).Append("</div>");
            if(!string.IsNullOrWhiteSpace(branding.Address))company.Append("<div>").Append(E(branding.Address)).Append("</div>");
            if(!string.IsNullOrWhiteSpace(branding.Phone))company.Append("<div>").Append(E(branding.Phone)).Append("</div>");
            company.Append("</section>");
        }
        var header=hasFiscal?$"""
            <div class="warning">HOMOLOGACIÓN ARCA<br>SIN VALIDEZ FISCAL</div>
            <h1>TICKET FISCAL DE PRUEBA <span class="ticket-letter">{(N(fiscal,"voucherType")==1?"A":"B")}<small class="voucher-code">Codigo {N(fiscal,"voucherType").ToString("00",CultureInfo.InvariantCulture)}</small></span></h1>
            <p class="meta">{E(S(fiscal,"issuerName"))} · CUIT {E(S(fiscal,"issuerCuit"))}</p>
            <p class="meta">{E(S(fiscal,"issuerAddress"))}</p>
            <p class="meta">Punto de venta {N(fiscal,"pointOfSale"):00000} · N.º {N(fiscal,"number"):00000000} · {Date(S(fiscal,"issueDate"))}</p>
            <p class="meta">Receptor: {E(S(fiscal,"receiverName","Consumidor final"))} · Documento {N(fiscal,"receiverDocumentType")}: {N(fiscal,"receiverDocumentNumber")}</p>
            """:"""<div class="warning">DOCUMENTO DE PRUEBA<br>NO FISCAL</div>""";
        var internalNote=Get(root,"internalNote");var isInternal=internalNote.ValueKind==JsonValueKind.Object;
        if(isInternal)
            header="<div class=\"warning\">NOTA DE CRÉDITO NO FISCAL</div><p class=\"meta\">Devolución "+N(internalNote,"number").ToString("0",CultureInfo.InvariantCulture)+"</p><p>Motivo: "+E(S(internalNote,"reason"))+"</p>";
        if(hasFiscal&&!string.IsNullOrWhiteSpace(S(fiscal,"receiverAddress")))header+="<p class=\"meta\">Domicilio: "+E(S(fiscal,"receiverAddress"))+"</p>";
        var taxes=new StringBuilder();
        if(hasFiscal)
        {
            taxes.Append("<h2>Desglose impositivo de prueba</h2><table>");
            foreach(var tax in Rows(fiscal,"vatBreakdown"))
            {
                var rate=N(tax,"ratePercent").ToString("0.##",Argentine);
                taxes.Append(PaymentRow("Neto gravado "+rate+"%",N(tax,"taxableBase"))).Append(PaymentRow("IVA "+rate+"% incluido",N(tax,"taxAmount")));
            }
            taxes.Append(OptionalRow("Exento",N(fiscal,"exemptAmount"))).Append(OptionalRow("No gravado",N(fiscal,"notTaxedAmount"))).Append("</table>");
        }
        var customer=S(sale,"customerName");var code=S(sale,"customerCode");
        var sections=new Dictionary<string,string>
        {
            ["BRANDING"]=company.ToString(),["FISCAL_HEADER"]=header,["BRANCH"]=E(S(root,"branch")),["TERMINAL"]=E(S(root,"terminal")),["CASHIER"]=E(S(root,"cashier")),
            ["DATE"]=Instant(S(sale,"confirmedAtUtc")),["CUSTOMER"]=customer.Length>0&&code.Length>0?"<p class=\"meta\">Cliente: "+E(customer)+" ("+E(code)+")</p>":"",
            ["ROWS"]=rows.ToString(),["DISCOUNT"]=N(sale,"discountAmount")>0?"<tr><td>Descuento global<small>"+E(S(sale,"discountReason"))+"</small></td><td>− $ "+Money(N(sale,"discountAmount"))+"</td></tr>":"",
            ["FISCAL_TAXES"]=taxes.ToString(),["PAYMENTS"]=payments.ToString(),["ACCOUNT_CHARGE"]=OptionalRow(isInternal?"Reintegro a cuenta corriente":"Cuenta corriente",N(sale,"accountChargeAmount")),
            ["CREDIT_APPLIED"]=OptionalRow("Saldo a favor aplicado",N(sale,"creditAppliedAmount")),["TOTAL"]=Money(N(sale,"total")),["CHANGE"]=OptionalRow("Vuelto",N(sale,"changeAmount")),
            ["FOOTER"]=isInternal?"Nota interna de devolución. No es un comprobante fiscal. Los importes conservan los descuentos originales. Esta copia no registra nuevos reintegros.":hasFiscal?"CAE "+E(S(fiscal,"cae"))+" · Vencimiento "+Date(S(fiscal,"caeExpiry"))+"<br>Homologación: no usar como comprobante válido. El QR corresponde solo a factura electrónica.":"Simulación de impresión. No es factura ni comprobante fiscal válido."
        };
        var template=isInternal?SaleTicketTemplate.Value.Replace("Pagos y saldo a cuenta","Reintegros y ajuste a cuenta",StringComparison.Ordinal):SaleTicketTemplate.Value;
        var html=TicketTokens().Replace(template,match=>sections[match.Groups[1].Value]);
        return html.Replace("</head>","<style>@media screen{html{background:#ececec}body{box-sizing:border-box;width:80mm;max-width:100%;margin:12px auto;padding:3mm;background:white;box-shadow:0 1px 12px #0002}} .copy{text-align:center;border:1px solid #555;padding:2mm;margin:0 0 4mm;font-weight:bold}</style></head>",StringComparison.Ordinal)
            .Replace("<body>","<body><div class=\"copy\">REIMPRESIÓN · COPIA</div>",StringComparison.Ordinal);
    }

    private static JsonElement Get(JsonElement element,string key)=>element.ValueKind==JsonValueKind.Object&&element.TryGetProperty(key,out var value)?value:default;
    private static string S(JsonElement element,string key,string fallback="")=>Get(element,key) is {ValueKind:JsonValueKind.String} value?value.GetString()??fallback:fallback;
    private static decimal N(JsonElement element,string key)=>Get(element,key) is {ValueKind:JsonValueKind.Number} value?value.GetDecimal():0;
    private static JsonElement.ArrayEnumerator Rows(JsonElement element,string key)=>Get(element,key) is {ValueKind:JsonValueKind.Array} value?value.EnumerateArray():EmptyArray.EnumerateArray();
    private static string E(string value)=>WebUtility.HtmlEncode(value);
    private static string Money(decimal value)=>decimal.Round(value,2,MidpointRounding.AwayFromZero).ToString("N2",Argentine);
    private static string Date(string value)=>DateOnly.TryParseExact(value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date)?date.ToString("dd/MM/yyyy",Argentine):"NR";
    private static string Instant(string value)=>DateTimeOffset.TryParse(value,CultureInfo.InvariantCulture,DateTimeStyles.None,out var date)?date.ToOffset(TimeSpan.FromHours(-3)).ToString("dd/MM/yyyy HH:mm",Argentine):"NR";
    private static void Summary(StringBuilder html,string name,decimal amount)=>html.Append("<tr><td>").Append(E(name)).Append("</td><td class=\"numeric\">$ ").Append(Money(amount)).Append("</td></tr>");
    private static string TaxLabel(JsonElement line)=>S(line,"taxTreatment") switch{"taxed"=>"IVA "+N(line,"taxRatePercent").ToString("0.##",Argentine)+" %","exempt"=>"Exento","notTaxed"=>"No gravado",_=>"—"};
    private static string TaxStatus(string value)=>value switch{"registered"=>"Responsable Inscripto","smallTaxpayer"=>"Monotributo","exempt"=>"Exento",_=>"Consumidor final"};
    private static string Payment(string value)=>value switch{"cash"=>"Efectivo","debit"=>"Débito","credit"=>"Crédito","transfer"=>"Transferencia","mercadoPago"=>"Mercado Pago","cheque"=>"Cheque",_=>value};
    private static string QrUrl(JsonElement fiscal,decimal total)
    {
        var payload=new Dictionary<string,object>{{"ver",1},{"fecha",S(fiscal,"issueDate")},{"cuit",long.Parse(S(fiscal,"issuerCuit"),CultureInfo.InvariantCulture)},{"ptoVta",N(fiscal,"pointOfSale")},{"tipoCmp",N(fiscal,"voucherType")},{"nroCmp",N(fiscal,"number")},{"importe",total},{"moneda","PES"},{"ctz",1},{"tipoCodAut","E"},{"codAut",long.Parse(S(fiscal,"cae"),CultureInfo.InvariantCulture)}};
        if(N(fiscal,"receiverDocumentType")!=99||N(fiscal,"receiverDocumentNumber")!=0){payload["tipoDocRec"]=N(fiscal,"receiverDocumentType");payload["nroDocRec"]=N(fiscal,"receiverDocumentNumber");}
        return "https://www.arca.gob.ar/fe/qr/?p="+Uri.EscapeDataString(Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(payload)));
    }
}
