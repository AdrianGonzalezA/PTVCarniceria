import { X509Certificate } from 'node:crypto';
import { isIP } from 'node:net';

/** An explicit leaf pin belongs only to this deployment. Other hosts retain Chromium verification. */
export function verifyPinnedApiCertificate(
  apiOrigin: string,
  expectedSha256: string,
  hostname: string,
  certificatePem: string,
  now = Date.now(),
): 0 | -2 | -3 {
  try {
    const api = new URL(apiOrigin);
    const host = api.hostname.replace(/^\[|\]$/g, '');
    if (hostname.toLowerCase() !== host.toLowerCase()) return -3;
    if (api.protocol !== 'https:' || !/^[0-9a-f]{64}$/i.test(expectedSha256)) return -2;
    const certificate = new X509Certificate(certificatePem);
    if (certificate.fingerprint256.replaceAll(':', '').toLowerCase() !== expectedSha256.toLowerCase())
      return -2;
    if (!Number.isFinite(now) || now < Date.parse(certificate.validFrom) || now > Date.parse(certificate.validTo))
      return -2;
    const matchesHost = isIP(host) ? certificate.checkIP(host) : certificate.checkHost(host, { subject: 'never' });
    return matchesHost ? 0 : -2;
  } catch {
    return -2;
  }
}
