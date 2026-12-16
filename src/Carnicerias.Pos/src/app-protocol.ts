import path from 'node:path';

const applicationOrigin = 'app://bundle';
const angularRoutes = new Set([
  '', '/', '/offline', '/pos', '/users', '/admin', '/admin/configuracion',
  '/admin/categories', '/admin/products', '/admin/taxes', '/admin/price-lists', '/admin/organization',
  '/admin/arca',
  '/admin/customers', '/admin/stock', '/admin/barcode-layouts', '/admin/pieces', '/admin/history',
  '/admin/accounts',
]);

export function resolveAppAsset(webRoot: string, candidate: string): string {
  const url = new URL(candidate);
  const rawPath = candidate.slice(applicationOrigin.length).split(/[?#]/u, 1)[0] ?? '';
  const decodedPath = decodeURIComponent(rawPath);

  if (
    url.protocol !== 'app:' ||
    url.hostname !== 'bundle' ||
    decodedPath.split('/').includes('..')
  ) {
    throw new Error('Invalid application asset path');
  }

  const relativePath = angularRoutes.has(decodedPath) ? 'index.html' : decodedPath.slice(1);
  const resolvedRoot = path.resolve(webRoot);
  const resolvedAsset = path.resolve(resolvedRoot, relativePath);
  const relative = path.relative(resolvedRoot, resolvedAsset);

  if (relative.startsWith('..') || path.isAbsolute(relative)) {
    throw new Error('Invalid application asset path');
  }

  return resolvedAsset;
}

export function toBackendUrl(candidate: string, backendOrigin: string, companyCode?:string): string | undefined {
  const url = new URL(candidate);
  if (url.protocol !== 'app:' || url.hostname !== 'bundle' || !url.pathname.startsWith('/api/')) {
    return undefined;
  }

  if(companyCode!==undefined&&!/^[A-Z0-9][A-Z0-9-]{0,38}[A-Z0-9]$/.test(companyCode))throw Error('POS_COMPANY_CODE_INVALID');
  const pathname=companyCode ? '/tenants/'+companyCode+(url.pathname==='/api/health'?'/api/health/ready':url.pathname) : url.pathname;
  return new URL(pathname+url.search, backendOrigin).toString();
}

export function toBackendRequest(
  request: Request,
  options: { readonly backendOrigin: string; readonly terminalCredential?: string;readonly companyCode?:string },
): Request {
  const backendUrl = toBackendUrl(request.url, options.backendOrigin, options.companyCode);
  if (!backendUrl) throw new Error('Invalid backend request');

  const forwarded = new Request(backendUrl, request);
  forwarded.headers.delete('X-Pos-Terminal-Credential');
  if (options.terminalCredential) {
    forwarded.headers.set('X-Pos-Terminal-Credential', options.terminalCredential);
  }
  return forwarded;
}
