import { describe, it, expect } from "vitest";
import { argentinaDate, argentinaDateTime } from "../src/argentina-date";
describe("Argentinian dates", () => {
  it("shows ISO fiscal dates as day/month/year without moving the calendar day", () => {
    expect(argentinaDate("2026-12-09")).toBe("09/12/2026");
  });
  it("uses the Argentinian date and 24-hour time for UTC instants", () => {
    expect(argentinaDateTime("2026-12-10T01:30:00Z")).toBe("09/12/2026 22:30");
  });
  it("does not display invalid dates as a valid fiscal date", () => {
    expect(() => argentinaDate("not-a-date")).toThrow();
  });
});
