// Prepara perfiles de laboratorio; nunca modifica La Rústica ni instala certificados en Windows.
const fs = require('node:fs');
const path = require('node:path');
const cp = require('node:child_process');
const { X509Certificate } = require('node:crypto');
const root = path.resolve(__dirname, '..');
if (process.platform !== 'win32') throw Error('Este preparador corresponde al laboratorio Windows.');
const branch = cp.execFileSync('git', ['branch', '--show-current'], { cwd: root, encoding: 'utf8', windowsHide: true }).trim();
if (branch !== 'feature/ArquitecturaNubeSASS') throw Error('Preparar Torito desde feature/ArquitecturaNubeSASS.');
const base = path.join(root, '.local-backups', 'clouddev');
const native = path.join(base, 'native');
if (!fs.existsSync(path.join(native, 'dist', 'main.js'))) throw Error('Falta compilar la caja cloud.');
const sshArgs = ['-o', 'BatchMode=yes', '-o', 'ConnectTimeout=8', '-o', 'StrictHostKeyChecking=yes',
  '-o', 'IdentitiesOnly=yes', '-i', path.join(process.env.USERPROFILE, '.ssh', 'vera_ri_vm'), 'usuario@10.10.0.7', 'python3 -'];
const remote = [
  'import json,pathlib,stat',
  'p=pathlib.Path("/home/usuario/carnicerias-saas-dev/.secrets")',
  'assert stat.S_IMODE(p.stat().st_mode)==0o700 and p.stat().st_uid==1000',
  'assert stat.S_IMODE((p/"installation.json").stat().st_mode)==0o600',
  'print(json.dumps({"installation":json.loads((p/"installation.json").read_text()),"adminPassword":(p/"admin_password").read_text(),"cashierPassword":(p/"cashier_password").read_text(),"certificate":(p/"tls.crt").read_text()}))'
].join('\n');
const source = JSON.parse(cp.execFileSync('C:/Windows/System32/OpenSSH/ssh.exe', sshArgs,
  { input: remote, encoding: 'utf8', windowsHide: true, timeout: 30000 }));
if (source.installation.code !== 'TORITO' || source.installation.terminals.length !== 2) throw Error('Instalación inesperada.');
const marker = path.join(native, '.cloud-lab');
if (fs.existsSync(marker) && JSON.parse(fs.readFileSync(marker, 'utf8')).tenantId !== source.installation.tenantId)
  throw Error('La carpeta nativa pertenece a otro tenant.');
const certificate = new X509Certificate(source.certificate);
if (!certificate.checkIP('10.10.0.7') || Date.now() > Date.parse(certificate.validTo)) throw Error('Certificado cloud inválido.');
const config = { apiOrigin: 'https://10.10.0.7:18444',
  trustedCertificateSha256: certificate.fingerprint256.replaceAll(':', '').toLowerCase() };
const privateDirectory = path.join(base, '.secrets');
fs.mkdirSync(privateDirectory, { recursive: true });
const account = process.env.USERDOMAIN + '\\' + process.env.USERNAME;
cp.execFileSync('icacls', [privateDirectory, '/inheritance:r', '/grant:r', account + ':(OI)(CI)F', 'SYSTEM:(OI)(CI)F'],
  { windowsHide: true, stdio: 'pipe' });
const access = { installation: source.installation, adminPassword: source.adminPassword, cashierPassword: source.cashierPassword };
fs.writeFileSync(path.join(privateDirectory, 'torito-access.json'), JSON.stringify(access));
fs.writeFileSync(path.join(privateDirectory, 'acceso-torito.txt'), [
  'Carnicerías Torito — laboratorio SaaS',
  'Portal: https://10.10.0.7:18444',
  'Código de empresa: TORITO',
  'Administrador: admin',
  'Contraseña: ' + source.adminPassword,
  '',
  'Cajeros: caja-centro / caja-norte',
  'Contraseña de cajeros: ' + source.cashierPassword,
  '',
  'Abrir cajas desde C:\\Proyectos\\Carnicerias:',
  'node tools\\Start-ToritoCloudLab.cjs centro',
  'node tools\\Start-ToritoCloudLab.cjs norte',
  '',
  'Operar Torito o La Rústica, un entorno a la vez: comparten integraciones.',
  'Datos comerciales ficticios; la facturación sigue en homologación.',
  'Este archivo y los tokens permanecen privados y fuera de Git.'
].join('\r\n'));
fs.writeFileSync(path.join(base, 'torito-server.crt'), source.certificate);
fs.writeFileSync(path.join(base, 'torito-pos-config.json'), JSON.stringify(config, null, 2));
fs.writeFileSync(marker, JSON.stringify({ tenantId: source.installation.tenantId, companyId: source.installation.companyId }));
fs.writeFileSync(path.join(native, 'package.json'), JSON.stringify({
  name: 'carnicerias-saas-lab', productName: 'Carnicerías Torito SaaS Lab', version: '0.1.0', main: 'dist/main.js'
}));
const modules = path.join(native, 'node_modules');
const expectedModules = path.join(root, 'src', 'Carnicerias.Pos', 'node_modules');
if (!fs.existsSync(modules)) fs.symlinkSync(expectedModules, modules, 'junction');
if (fs.realpathSync(modules).toLowerCase() !== fs.realpathSync(expectedModules).toLowerCase())
  throw Error('Dependencias nativas inesperadas.');
fs.cpSync(path.join(base, 'publish-web', 'browser'), path.join(native, 'web'), { recursive: true });
console.log('Torito preparado: perfiles separados, certificado limitado al servidor y acceso privado. No se abrieron ventanas.');
