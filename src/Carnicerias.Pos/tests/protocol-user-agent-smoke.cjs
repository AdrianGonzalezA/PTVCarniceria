// Real Chromium custom-protocol regression. No window is created and no DOM is inspected.
const path = require('node:path');
const { app, protocol, session, WebContentsView } = require('electron');
const buildArg = process.argv.find(arg => arg.startsWith('--build-dir='));
const build = buildArg ? buildArg.slice('--build-dir='.length) : path.join(__dirname, '..', 'dist');
const { toAsciiUserAgent } = require(path.join(build, 'http-user-agent.js'));
app.setName('Carnicerías Torito SaaS Lab');
app.setVersion('0.1.0');
app.disableHardwareAcceleration();
const dataArg = process.argv.find(arg => arg.startsWith('--test-data='));
if (!dataArg) throw Error('Configure un directorio de datos exclusivo con --test-data=');
app.setPath('userData', dataArg.slice('--test-data='.length));
protocol.registerSchemesAsPrivileged([{ scheme: 'app', privileges: {
  corsEnabled: true, standard: true, secure: true, supportFetchAPI: true
} }]);
app.whenReady().then(async () => {
  if (!process.argv.includes('--raw-agent')) {
    const agent = toAsciiUserAgent(app.userAgentFallback);
    app.userAgentFallback = agent;
    session.defaultSession.setUserAgent(agent);
  }
  let finish;
  const complete = new Promise(resolve => { finish = resolve; });
  const requests = new Set();
  protocol.handle('app', request => {
    const route = new URL(request.url).pathname;
    requests.add(route);
    if (route === '/passed') { finish(); return new Response('ok'); }
    if (route === '/module.js') return new Response("fetch('/api/health').then(()=>fetch('/passed'))",
      { headers: { 'Content-Type': 'application/javascript' } });
    if (route === '/api/health') return new Response('{}',
      { headers: { 'Content-Type': 'application/json' } });
    return new Response('<html><base href="/"><script type="module" src="/module.js"></script></html>',
      { headers: { 'Content-Type': 'text/html' } });
  });
  const renderer = new WebContentsView({ webPreferences: {
    sandbox: true, contextIsolation: true, nodeIntegration: false
  } });
  const timeout = setTimeout(() => {
    console.error('Falló carga de documento/módulo/API por el protocolo.');
    app.exit(1);
  }, 5000);
  await renderer.webContents.loadURL('app://bundle/pos');
  await complete;
  if (!['/pos', '/module.js', '/api/health', '/passed'].every(route => requests.has(route)))
    throw Error('Carga incompleta');
  clearTimeout(timeout);
  console.log('Documento, módulo y petición API completados sin ventana visible.');
  app.exit(0);
}).catch(() => { console.error('Falló prueba de protocolo.'); app.exit(1); });
