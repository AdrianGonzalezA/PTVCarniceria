# Root-owned Certbot adapter; reuses existing cPanel transport/credentials/shared DNS lock.
import importlib.machinery,importlib.util,os,pathlib,stat,sys
SOURCE=pathlib.Path('/usr/local/sbin/ri-cpanel-dns')
DOMAIN='clover-sandbox.rinformaticos.com.ar'
def bind_scope(plugin, requested):
    if requested!=DOMAIN or plugin.ZONE!='rinformaticos.com.ar' or plugin.DOMAIN!='process.rinformaticos.com.ar' or plugin.NAME!='_acme-challenge.process.rinformaticos.com.ar.':
        raise ValueError('DNS scope or protected helper interface mismatch')
    plugin.DOMAIN=DOMAIN
    plugin.NAME='_acme-challenge.'+DOMAIN+'.'
def main():
    if os.geteuid()!=0 or len(sys.argv)!=2 or sys.argv[1] not in {'auth','cleanup'}:raise ValueError('Root ACME action required')
    metadata=SOURCE.lstat()
    if not stat.S_ISREG(metadata.st_mode) or metadata.st_uid!=0 or metadata.st_mode&0o022:raise ValueError('Untrusted DNS helper')
    sys.dont_write_bytecode=True
    loader=importlib.machinery.SourceFileLoader('ri_clover_cpanel_dns',str(SOURCE));spec=importlib.util.spec_from_loader(loader.name,loader);plugin=importlib.util.module_from_spec(spec);loader.exec_module(plugin)
    bind_scope(plugin,os.environ.get('CERTBOT_DOMAIN',''))
    previous=sys.argv
    try:sys.argv=[str(SOURCE),previous[1]];plugin.main()
    finally:sys.argv=previous
if __name__=='__main__':
    try:main()
    except Exception as error:print('CLOVER_DNS_HOOK_FAILED '+type(error).__name__,file=sys.stderr);sys.exit(1)
