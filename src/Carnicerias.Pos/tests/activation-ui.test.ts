import {describe,it,expect,vi} from 'vitest';
import {readFile} from 'node:fs/promises';import vm from 'node:vm';
import {JSDOM} from '../../Carnicerias.Web/node_modules/jsdom/lib/api.js';
async function screen(pending=false){
 const html=await readFile(new URL('../activation/index.html',import.meta.url),'utf8');const script=await readFile(new URL('../activation/activation.js',import.meta.url),'utf8');
 const dom=new JSDOM(html,{runScripts:'outside-only',url:'file:///activation/index.html'});
 const activate=vi.fn().mockResolvedValue({ok:false,message:'Código vencido. Generá otro.'});
 Object.defineProperty(dom.window,'activation',{value:{defaults:async()=>({server:'https://cloud.test',fingerprint:'',hasPending:pending}),activate}});
 new vm.Script(script).runInContext(dom.getInternalVMContext());await new Promise(resolve=>setTimeout(resolve,0));return {dom,activate,page:dom.window.document};
}
describe('asistente de instalación',()=>{
 it('presenta servidor y código con etiquetas, recupera error y permite reintento',async()=>{
 const {dom,activate,page}=await screen();try{
 expect(page.querySelector<HTMLLabelElement>('label[for="server"]')?.textContent).toContain('Servidor');
 page.querySelector<HTMLInputElement>('#code')!.value='PILOTO.'+'A'.repeat(43);
 page.querySelector('form')!.dispatchEvent(new dom.window.Event('submit',{cancelable:true}));await new Promise(resolve=>setTimeout(resolve,0));
 expect(activate).toHaveBeenCalledWith({server:'https://cloud.test',code:'PILOTO.'+'A'.repeat(43),fingerprint:''});expect(page.querySelector('[role="status"]')?.textContent).toContain('Código vencido');expect(page.querySelector<HTMLButtonElement>('#submit')!.disabled).toBe(false);
 }finally{dom.window.close();}});
 it('reanuda desde la PC sin ingresar ni exponer código o prueba pendientes',async()=>{
 const {dom,activate,page}=await screen(true);try{
 expect(page.querySelector<HTMLButtonElement>('#resume')!.hidden).toBe(false);expect(page.querySelector<HTMLInputElement>('#code')!.value).toBe('');
 page.querySelector<HTMLButtonElement>('#resume')!.click();await new Promise(resolve=>setTimeout(resolve,0));expect(activate).toHaveBeenCalledWith(null);
 }finally{dom.window.close();}});
});
