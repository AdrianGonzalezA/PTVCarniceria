import { describe, it, expect } from "vitest";
import { createReceiptPreviewHtml } from "../src/receipt-preview";
import { validateReceiptRequest } from "../src/receipt-pdf";
const receipt = {
  saleId: "original-sale",
  branch: "Alta Córdoba",
  terminal: "Caja 1",
  cashier: "original-cashier",
  confirmedAtUtc: "2026-12-07T12:00:00Z",
  total: 121,
  changeAmount: 0,
  lines: [
    {
      code: "001",
      name: "Artículo",
      unit: "u",
      quantity: 1,
      unitPrice: 121,
      lineTotal: 121,
    },
  ],
  payments: [{ method: "cash", tenderedAmount: 121, appliedAmount: 121 }],
};
describe("receipt copies", () => {
  it("marks a stored receipt as a reprint without changing its original identity or amount", async () => {
    const html = await createReceiptPreviewHtml({ ...receipt, copy: true });
    expect(html).toContain("REIMPRESIÓN");
    expect(html).not.toContain("original-sale");
    expect(validateReceiptRequest({...receipt,copy:true}).saleId).toBe("original-sale");
    expect(html).toContain("original-cashier");
    expect(html).toContain("121,00");
  });
  it("leaves original receipt presentation unchanged", async () => {
    expect(await createReceiptPreviewHtml(receipt)).not.toContain(
      "REIMPRESIÓN",
    );
  });
  it("preserves repeated operations up to the checkout limit", () => {
    const copy = validateReceiptRequest({
      ...receipt,
      payments: Array.from({ length: 20 }, () => ({
        method: "debit",
        tenderedAmount: 6.05,
        appliedAmount: 6.05,
      })),
    });
    expect(copy.payments).toHaveLength(20);
    expect(() =>
      validateReceiptRequest({
        ...receipt,
        payments: Array.from({ length: 21 }, () => receipt.payments[0]),
      }),
    ).toThrow("Invalid receipt detail");
  });
  it("rejects malformed copy flags", () => {
    expect(() => validateReceiptRequest({ ...receipt, copy: "yes" })).toThrow();
  });
});
