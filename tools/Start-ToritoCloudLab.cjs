const fs = require('node:fs');
const path = require('node:path');
const https = require('node:https');
const cp = require('node:child_process');
const { X509Certificate } = require('node:crypto');
const root = path.resolve(__dirname, '..');
const base = path.join(root, '.local-backups', 'clouddev');
const selection = process.argv[2];
if (!['centro', 'norte', '--check'].includes(selection)) {
  console.error('Uso: node tools/Start-ToritoCloudLab.cjs centro|norte|--check');
  process.exit(2);
}
const configPath = path.join(base, 'torito-pos-config.json');
const config = JSON.parse(fs.readFileSync(configPath, 'utf8'));
const certificatePem = fs.readFileSync(path.join(base, 'torito-server.crt'), 'utf8');
const certificate = new X509Certificate(certificatePem);
if (config.apiOrigin !== 'https://10.10.0.7:18444' ||
    config.trustedCertificateSha256 !== certificate.fingerprint256.replaceAll(':', '').toLowerCase())
  throw Error('Configuración cloud inesperada. Volver a preparar los perfiles.');
const access = JSON.parse(fs.readFileSync(path.join(base, '.secrets', 'torito-access.json'), 'utf8'));
const native = path.join(base, 'native');
if (JSON.parse(fs.readFileSync(path.join(native, '.cloud-lab'), 'utf8')).tenantId !== access.installation.tenantId)
  throw Error('El perfil pertenece a otro tenant.');
const request = https.get(config.apiOrigin + '/tenants/TORITO/api/health/ready', { ca: certificatePem, timeout: 10000 }, response => {
  let content = '';
  response.setEncoding('utf8');
  response.on('data', chunk => { content += chunk; });
  response.on('end', () => {
    try {
      if (response.statusCode !== 200 || JSON.parse(content).tenant !== 'TORITO') throw Error('Torito no está listo.');
      if (selection === '--check') {
        console.log('Torito saludable; HTTPS, perfil y certificado comprobados sin abrir ventanas.');
        return;
      }
      const branchName = selection === 'centro' ? 'Sucursal Centro' : 'Sucursal Norte';
      const terminal = access.installation.terminals.find(t => t.branchName === branchName);
      if (!terminal || !/^[A-Za-z0-9_-]{43}$/.test(terminal.credential)) throw Error('Credencial de caja inválida.');
      const env = { ...process.env, CARNICERIAS_POS_TERMINAL_TOKEN: terminal.credential };
      delete env.ELECTRON_RUN_AS_NODE;
      const log = path.join(base, 'torito-' + selection + '.log');
      const output = fs.openSync(log, 'a');
      const child = cp.spawn(path.join(root, 'src', 'Carnicerias.Pos', 'node_modules', 'electron', 'dist', 'electron.exe'),
        [native, '--pos-profile=caja-torito-' + selection, '--pos-config=' + configPath],
        { cwd: native, env, detached: true, windowsHide: true, stdio: ['ignore', output, output] });
      child.on('error', () => { console.error('No se pudo abrir la caja Torito.'); process.exitCode = 1; });
      child.unref();
      fs.closeSync(output);
      console.log('Caja Torito ' + branchName + ' solicitada. No ejecutar cobros en La Rústica al mismo tiempo.');
    } catch (error) {
      console.error(error.message);
      process.exitCode = 1;
    }
  });
});
request.on('timeout', () => request.destroy(new Error('Tiempo de conexión agotado.')));
request.on('error', () => {
  console.error('No se pudo conectar con Torito. Revisar el servidor o preparar de nuevo el certificado.');
  process.exitCode = 1;
});
