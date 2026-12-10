/** Chromium headers crossing the custom-protocol bridge must remain printable ASCII. */
export function toAsciiUserAgent(value: string): string {
  return value.normalize('NFKD').replace(/[^\x20-\x7e]/gu, '');
}
