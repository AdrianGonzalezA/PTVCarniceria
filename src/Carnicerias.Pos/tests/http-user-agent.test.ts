import { describe, expect, it } from 'vitest';
import { toAsciiUserAgent } from '../src/http-user-agent';

describe('Electron protocol HTTP user agent', () => {
  it('removes diacritics that corrupt secondary protocol requests', () => {
    const result = toAsciiUserAgent('Mozilla/5.0 CarniceríasToritoSaaSLab/0.1.0');
    expect(result).toBe('Mozilla/5.0 CarniceriasToritoSaaSLab/0.1.0');
    expect([...result].every(character => character.charCodeAt(0) <= 127)).toBe(true);
    expect(() => new Headers({ 'User-Agent': result })).not.toThrow();
  });
  it('preserves existing ASCII agents', () => {
    expect(toAsciiUserAgent('Mozilla/5.0 Carnicerias/0.1.0 Chrome/152.0'))
      .toBe('Mozilla/5.0 Carnicerias/0.1.0 Chrome/152.0');
  });
  it('removes control characters and characters outside HTTP ASCII', () => {
    expect(toAsciiUserAgent('POS\r\n/1.0 🐮')).toBe('POS/1.0 ');
  });
});
