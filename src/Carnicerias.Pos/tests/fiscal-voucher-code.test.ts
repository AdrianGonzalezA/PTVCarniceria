import { describe, expect, it } from "vitest";
import { createFiscalInvoiceHtml } from "../src/fiscal-invoice";
import { createReceiptHtml, type ReceiptRequest } from "../src/receipt-pdf";
import { formatSerialReceipt } from "../src/serial-receipt";
import { formatEscPosReceipt } from "../src/escpos-receipt";

function receipt(voucherType: 1 | 6 | 3 | 8): ReceiptRequest {
  const note = voucherType === 3 || voucherType === 8;
  return {
    saleId: "fixture-sale", documentType: "electronicInvoice", branch: "La Rústica",
    terminal: "Caja 1", cashier: "demo", confirmedAtUtc: "2026-12-09T15:00:00Z",
    total: 121, changeAmount: 0, accountChargeAmount: 0, creditAppliedAmount: 0,
    customerCode: null, customerName: null,
    lines: [{ code: "1", name: "Artículo", unit: "u", quantity: 1, unitPrice: 121,
      lineTotal: 121, netAfterDiscount: 121, taxableBase: 100, taxAmount: 21,
      taxRatePercent: 21, taxTreatment: "taxed" }],
    payments: [{ method: "cash", tenderedAmount: 121, appliedAmount: 121 }],
    fiscal: { saleDocumentType: "ElectronicInvoice", voucherType, issuerCuit: "30710106513",
      issuerName: "Emisor", issuerAddress: "Dirección", issuerIibb: null,
      issuerActivityStartDate: null, pointOfSale: 99, number: 1, issueDate: "2026-12-09",
      receiverName: "Cliente", receiverAddress: "Dirección cliente",
      receiverTaxStatus: voucherType === 1 || voucherType === 3 ? "registered" : "finalConsumer", receiverDocumentType: 80, receiverDocumentNumber: 30710000001,
      vatBreakdown: [{ ratePercent: 21, taxableBase: 100, taxAmount: 21 }],
      exemptAmount: 0, notTaxedAmount: 0, cae: "86491146776380", caeExpiry: "2026-12-19" },
    ...(note ? { creditNote: { returnId: "fixture-return", number: 1, reason: "Prueba",
      originalVoucherType: voucherType === 3 ? 1 as const : 6 as const,
      originalPointOfSale: 99, originalNumber: 1, originalIssueDate: "2026-12-08" } } : {}),
  };
}
describe("ARCA voucher code placement", () => {
  it.each([1, 6, 3, 8] as const)("places Codigo XX directly below the letter for voucher %s", async (voucher) => {
    const html = await createFiscalInvoiceHtml(receipt(voucher));
    const letter = voucher === 1 || voucher === 3 ? "A" : "B";
    expect(html).toContain('<span class="badge">' + letter + '<small class="voucher-code">Codigo ' + String(voucher).padStart(2, "0") + '</small></span>');
    expect(html).not.toContain("Código Nº");
  });
  it.each([1, 6] as const)("includes the code in fiscal tickets and text printouts for voucher %s", (voucher) => {
    const invoice = receipt(voucher);
    const ticket: ReceiptRequest = { ...invoice, documentType: "fiscalTicket",
      fiscal: { ...invoice.fiscal!, saleDocumentType: "FiscalTicket" } };
    const code = "Codigo " + String(voucher).padStart(2, "0");
    expect(createReceiptHtml(ticket)).toContain('<small class="voucher-code">' + code + '</small>');
    expect(formatSerialReceipt(invoice)).toContain((voucher === 1 ? "A" : "B").padStart(20).padEnd(40) + "\r\n" + code.padStart(24).padEnd(40));
    const thermal = formatEscPosReceipt(invoice, 80).toString("ascii").replace(/\x1b\x61[\x00\x01]/g, "").replace(/\x1d\x21[\x00\x11]/g, "");
    expect(thermal).toContain("FACTURA\n" + (voucher === 1 ? "A" : "B") + "\n" + code + "\n");
  });
});
