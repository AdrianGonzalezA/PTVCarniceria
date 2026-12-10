import { readFileSync } from 'node:fs';
import { X509Certificate } from 'node:crypto';
import { describe, expect, it } from 'vitest';
import { verifyPinnedApiCertificate } from '../src/api-certificate-policy';
import { parseDeploymentConfig } from '../src/deployment-config';

const pem = readFileSync(new URL('./fixtures/cloud-lab-certificate.pem', import.meta.url), 'utf8');
const certificate = new X509Certificate(pem);
const fingerprint = certificate.fingerprint256.replaceAll(':', '').toLowerCase();
const now = Date.parse(certificate.validFrom) + 1000;
const api = 'https://10.10.0.7:18444';

describe('API certificate pin scoped to one deployment', () => {
  it('accepts only the configured certificate for the configured host while valid', () => {
    expect(verifyPinnedApiCertificate(api, fingerprint, '10.10.0.7', pem, now)).toBe(0);
  });
  it('rejects a different certificate fingerprint', () => {
    expect(verifyPinnedApiCertificate(api, '0'.repeat(64), '10.10.0.7', pem, now)).toBe(-2);
  });
  it('does not override Chromium verification for other servers', () => {
    expect(verifyPinnedApiCertificate(api, fingerprint, 'example.test', pem, now)).toBe(-3);
  });
  it('rejects expired or not-yet-valid certificates', () => {
    expect(verifyPinnedApiCertificate(api, fingerprint, '10.10.0.7', pem, Date.parse(certificate.validTo) + 1000)).toBe(-2);
    expect(verifyPinnedApiCertificate(api, fingerprint, '10.10.0.7', pem, Date.parse(certificate.validFrom) - 1000)).toBe(-2);
  });
  it('still checks the certificate subject alternative name', () => {
    expect(verifyPinnedApiCertificate('https://10.10.0.8:18444', fingerprint, '10.10.0.8', pem, now)).toBe(-2);
  });
  it('rejects malformed certificates and insecure origins', () => {
    expect(verifyPinnedApiCertificate(api, fingerprint, '10.10.0.7', 'invalid', now)).toBe(-2);
    expect(verifyPinnedApiCertificate('http://10.10.0.7:18444', fingerprint, '10.10.0.7', pem, now)).toBe(-2);
  });
  it('requires a valid explicit SHA-256 pin on an HTTPS deployment', () => {
    expect(parseDeploymentConfig({ apiOrigin: api, trustedCertificateSha256: fingerprint }, true))
      .toEqual({ apiOrigin: api, trustedCertificateSha256: fingerprint });
    for (const trustedCertificateSha256 of ['', 'bad', 123, 'g'.repeat(64)]) {
      expect(() => parseDeploymentConfig({ apiOrigin: api, trustedCertificateSha256 }, true)).toThrow();
    }
    expect(() => parseDeploymentConfig({ apiOrigin: 'http://localhost:5197', trustedCertificateSha256: fingerprint }, false)).toThrow();
  });
});
