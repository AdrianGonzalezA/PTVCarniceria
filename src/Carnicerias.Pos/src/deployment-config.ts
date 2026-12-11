import path from 'node:path';
import { isIP } from 'node:net';

export interface SerialDeviceConfig {
  readonly port: string;
  readonly baudRate: number;
}

export interface ScaleDeviceConfig extends SerialDeviceConfig {
  readonly driver?: 'serial-scale' | 'virtual-scale';
}

export interface DeploymentConfig {
  readonly apiOrigin: string;
  readonly companyCode?: string;
  readonly trustedCertificateSha256?: string;
}

const developmentConfig: DeploymentConfig = {
  apiOrigin: 'http://localhost:5197',
};

function record(value: unknown): Record<string, unknown> {
  if (typeof value !== 'object' || value === null || Array.isArray(value))
    throw new Error('POS_CONFIG_INVALID');
  return value as Record<string, unknown>;
}

function privateIpv4(host: string): boolean {
  if (isIP(host) !== 4) return false;
  const [a, b = -1] = host.split('.').map(Number);
  return a === 10 || (a === 172 && b >= 16 && b <= 31) || (a === 192 && b === 168);
}

function apiOrigin(value: unknown, allowInsecureLan: unknown): string {
  if (typeof value !== 'string') throw new Error('POS_API_ORIGIN_INVALID');
  let url: URL;
  try { url = new URL(value); }
  catch { throw new Error('POS_API_ORIGIN_INVALID'); }
  if (url.username || url.password || url.pathname !== '/' || url.search || url.hash ||
      (url.protocol !== 'http:' && url.protocol !== 'https:'))
    throw new Error('POS_API_ORIGIN_INVALID');
  if (url.protocol === 'http:' && url.hostname !== 'localhost' &&
      url.hostname !== '127.0.0.1' && !(allowInsecureLan === true && privateIpv4(url.hostname)))
    throw new Error('POS_API_ORIGIN_REQUIRES_HTTPS');
  return url.origin;
}

export function parseDeploymentConfig(value: unknown, packaged: boolean): DeploymentConfig {
  if (value === undefined) {
    if (packaged) throw new Error('POS_CONFIG_REQUIRED');
    return developmentConfig;
  }
  const input = record(value);
  const origin = apiOrigin(input.apiOrigin, input.allowInsecureLan);
  const companyCode=input.companyCode;
  if(companyCode!==undefined&&(typeof companyCode!=='string'||!/^([A-Z0-9][A-Z0-9-]{0,38}[A-Z0-9])$/.test(companyCode)))throw new Error('POS_COMPANY_CODE_INVALID');
  const pin = input.trustedCertificateSha256;
  if (pin !== undefined && (typeof pin !== 'string' || !/^[0-9a-f]{64}$/i.test(pin) ||
      new URL(origin).protocol !== 'https:'))
    throw new Error('POS_API_CERTIFICATE_PIN_INVALID');
  return { apiOrigin: origin, ...(typeof companyCode === 'string' ? {companyCode} : {}), ...(typeof pin === 'string' ? { trustedCertificateSha256: pin.toLowerCase() } : {}) };
}

export function resolveConfigPath(args: readonly string[]): string | undefined {
  const paths = args.filter((arg) => arg.startsWith('--pos-config='));
  if (paths.length === 0) return undefined;
  const selected = paths[0]?.slice('--pos-config='.length) ?? '';
  if (paths.length !== 1 || !path.isAbsolute(selected)) throw new Error('POS_CONFIG_PATH_INVALID');
  return selected;
}
