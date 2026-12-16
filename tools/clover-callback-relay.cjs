// Lab-only OAuth relay. Never forwards business APIs, cookies or authorization headers.
const http = require('node:http');
const https = require('node:https');
const fs = require('node:fs');
function callbackPath(raw, method, codes) {
  if (method !== 'GET' || typeof raw !== 'string' || raw.length > 8192 || !raw.startsWith('/') || raw.startsWith('//')) return null;
  const url = new URL(raw, 'http://localhost');
  const match = /^\/tenants\/([A-Z0-9]+(?:-[A-Z0-9]+)*)\/clover\/callback$/.exec(url.pathname);
  if (!match || !codes.includes(match[1]) || raw.split('?')[0] !== url.pathname) return null;
  return url.pathname + url.search;
}
function createRelay({upstream, ca, codes}) {
  if (upstream !== 'https://10.10.0.7:18444' || !Array.isArray(codes) || !codes.length || codes.some(c => !/^[A-Z0-9]+(?:-[A-Z0-9]+)*$/.test(c))) throw Error('Invalid lab relay configuration');
  return http.createServer((req, res) => {
    res.setHeader('Cache-Control', 'no-store');
    if (req.method === 'GET' && req.url === '/clover/status') {
      res.setHeader('Content-Type', 'application/json');res.end(JSON.stringify({status:'ready',relay:'ri-pos-saas',payments:false}));return;
    }
    const target = callbackPath(req.url, req.method, codes);
    if (!target) {res.writeHead(404);res.end();return;}
    const remote = https.request(upstream + target, {method:'GET', ca, rejectUnauthorized:true, headers:{Accept:'text/html'}, timeout:25000}, reply => {
      res.writeHead(reply.statusCode || 502, {'Content-Type':reply.headers['content-type'] || 'text/plain', 'Cache-Control':'no-store'});
      reply.pipe(res);
    });
    remote.on('timeout', () => remote.destroy());
    remote.on('error', () => {if (!res.headersSent) res.writeHead(502);res.end('No se pudo completar la conexión con el SaaS.');});
    req.on('aborted', () => remote.destroy());remote.end();
  });
}
if (require.main === module) {
  try {
    const config = JSON.parse(fs.readFileSync(process.argv[2], 'utf8'));
    const server = createRelay({...config, ca:fs.readFileSync(config.certificatePath)});
    server.listen(5198, '127.0.0.1', () => console.log('Clover SaaS callback relay listening on 127.0.0.1:5198'));
    server.on('error', () => {console.error('No se pudo iniciar el relay Clover');process.exitCode=1;});
  } catch {console.error('Configuración del relay Clover inválida');process.exitCode=1;}
}
module.exports = {callbackPath,createRelay};
