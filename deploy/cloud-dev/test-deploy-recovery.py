"""Exercise rollback orchestration with a fake Docker CLI; no services or databases."""
import ast,pathlib,tempfile,types,unittest
source=pathlib.Path(__file__).with_name('deploy-application.py').read_text()
tree=ast.parse(source)
handler=next(node for node in tree.body if isinstance(node,ast.Try)).handlers[0]
assert isinstance(handler.body[-1],ast.Raise)
rollback=compile(ast.Module(body=handler.body[:-1],type_ignores=[]),'rollback-contract','exec')
class RecoveryTests(unittest.TestCase):
 def exercise(self,started,health=None,restart=0):
  commands=[];states=[]
  def require(condition,message):
   if not condition:raise AssertionError(message)
  def run(args,**kwargs):commands.append(args);return ''
  def worker_state():
   state={'Id':'old-container','State':{'Running':True},'RestartCount':restart};states.append(state);return state
  with tempfile.TemporaryDirectory() as folder:
   config={'Image':'carnicerias/saas-bootstrap:previous'}
   if health is not None:config['Healthcheck']=health
   values={'worker_state':worker_state,'worker_update_started':started,'run':run,'previous_application':'CARNICERIAS_API_IMAGE=previous\nCARNICERIAS_BOOTSTRAP_IMAGE=previous\n','ROOT':pathlib.Path(folder),'seed_image':'current','compose':['docker','compose'],'previous_worker_running':True,'start_provisioner':True,'old_worker':{'Config':config},'json':__import__('json'),'require':require,'time':types.SimpleNamespace(sleep=lambda _:None)}
   exec(rollback,values)
   self.assertFalse((pathlib.Path(folder)/'worker-rollback.compose.json').exists())
  return commands,states
 def test_api_failure_preserves_worker_not_yet_updated(self):
  commands,states=self.exercise(False)
  self.assertFalse(any('stop' in c or 'provisioner' in c for c in commands));self.assertEqual(len(states),1)
 def test_previous_worker_without_health_starts_and_is_observed(self):
  commands,states=self.exercise(True)
  worker=next(c for c in commands if 'provisioner' in c)
  self.assertNotIn('--wait',worker);self.assertEqual(len(states),7)
 def test_previous_disabled_probe_does_not_wait_for_health(self):
  commands,_=self.exercise(True,{'Test':['NONE']})
  self.assertNotIn('--wait',next(c for c in commands if 'provisioner' in c))
 def test_previous_real_probe_keeps_health_wait(self):
  commands,states=self.exercise(True,{'Test':['CMD','dotnet','probe'],'Interval':15000000000,'Timeout':10000000000,'Retries':5})
  self.assertIn('--wait',next(c for c in commands if 'provisioner' in c));self.assertEqual(len(states),1)
 def test_restarting_worker_is_not_accepted(self):
  with self.assertRaises(AssertionError):self.exercise(True,restart=1)
if __name__=='__main__':unittest.main()
