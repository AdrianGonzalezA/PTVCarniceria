import { describe,it,expect } from 'vitest';
import { validateReceiptBranding,brandingHtml,thermalLogo } from '../src/receipt-branding';
const png='data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAYAAAD0In+KAAAADklEQVR4AWMAgv8MQAAABQQBAEWTFSEAAAAASUVORK5CYII=';
describe('company receipt branding',()=>{
 it('escapes names and accepts only bounded local PNG images',()=>{
  const brand=validateReceiptBranding({displayName:'La Rústica <script>',printLogoDataUrl:png,address:null,phone:null});
  expect(brandingHtml(brand)).toContain('La Rústica &lt;script&gt;');
  expect(brandingHtml(brand)).not.toContain('<script>');
  expect(()=>validateReceiptBranding({displayName:'X',printLogoDataUrl:'https://example.com/logo.png'})).toThrow();
  expect(()=>validateReceiptBranding({displayName:'X',printLogoDataUrl:'data:image/svg+xml;base64,PHN2Zz4='})).toThrow();
 });
 it('flattens transparent pixels to white and emits a bounded ESC/POS raster',()=>{
  const command=thermalLogo(png,384);
  expect([...command.subarray(0,8)]).toEqual([29,118,48,0,1,0,1,0]);
  expect(command[8]).toBe(128);
 });
 it('preserves receipts without a configured logo',()=>{
  expect(validateReceiptBranding(undefined)).toBeUndefined();expect(brandingHtml(undefined)).toBe('');
  expect(brandingHtml({displayName:'La Rústica',printLogoDataUrl:null,address:null,phone:null})).toContain('La Rústica');
 });
});
