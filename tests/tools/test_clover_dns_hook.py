import importlib.util,pathlib,types,unittest
path=pathlib.Path(__file__).resolve().parents[2]/'deploy/cloud-dev/nginx/clover-dns-hook.py'
spec=importlib.util.spec_from_file_location('clover_hook',path);hook=importlib.util.module_from_spec(spec);spec.loader.exec_module(hook)
class ScopeTests(unittest.TestCase):
 def source(self):return types.SimpleNamespace(ZONE='rinformaticos.com.ar',DOMAIN='process.rinformaticos.com.ar',NAME='_acme-challenge.process.rinformaticos.com.ar.',CONFIG=object(),STATE=object())
 def test_same_zone_retargets_only_clover_challenge_and_preserves_protected_state(self):
  source=self.source();config=source.CONFIG;state=source.STATE;hook.bind_scope(source,hook.DOMAIN)
  self.assertEqual(source.DOMAIN,hook.DOMAIN);self.assertEqual(source.NAME,'_acme-challenge.'+hook.DOMAIN+'.');self.assertIs(source.CONFIG,config);self.assertIs(source.STATE,state)
 def test_other_domains_and_delegated_target_are_rejected(self):
  for target in ['', 'process.rinformaticos.com.ar','ridocflowia.rinformaticos.com.ar','*.rinformaticos.com.ar','clover-sandbox.rinformaticos.com.ar.evil.invalid']:
   with self.subTest(target=target):
    source=self.source()
    with self.assertRaises(ValueError):hook.bind_scope(source,target)
    self.assertEqual(source.DOMAIN,'process.rinformaticos.com.ar')
 def test_changed_protected_helper_is_rejected(self):
  for field,value in [('ZONE','other.invalid'),('DOMAIN','other.rinformaticos.com.ar'),('NAME','_acme-challenge.other.rinformaticos.com.ar.')]:
   with self.subTest(field=field):
    source=self.source();setattr(source,field,value)
    with self.assertRaises(ValueError):hook.bind_scope(source,hook.DOMAIN)
if __name__=='__main__':unittest.main()
