import {mkdtemp,readFile,writeFile,rm} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import path from 'node:path';
import {afterEach,expect,it} from 'vitest';
import {ArcaSimulationControl} from '../src/arca-simulation-control';
const company='102ee262-53e1-48ed-9756-7c2c84bccb44';
const folders:string[]=[];
afterEach(async()=>{for(const folder of folders.splice(0))await rm(folder,{recursive:true,force:true});});
it('switches disconnection on and off while preserving the configured company',async()=>{
 const folder=await mkdtemp(path.join(tmpdir(),'ri-pos-arca-'));folders.push(folder);
 const file=path.join(folder,'appsettings.Simulation.Local.json');
 await writeFile(file,JSON.stringify({ArcaSimulation:{Enabled:true,CompanyId:company,Disconnected:false},Other:'preserved'}));
 const control=new ArcaSimulationControl(file,company);
 expect(await control.getState()).toEqual({configured:true,disconnected:false});
 expect(await control.setDisconnected(true)).toEqual({configured:true,disconnected:true});
 expect(JSON.parse(await readFile(file,'utf8')).Other).toBe('preserved');
 expect(await control.setDisconnected(false)).toEqual({configured:true,disconnected:false});
 expect(JSON.parse(await readFile(file,'utf8')).ArcaSimulation.CompanyId).toBe(company);
});
it('does not enable an unconfigured control',async()=>{
 const control=new ArcaSimulationControl(undefined,company);
 expect(await control.getState()).toEqual({configured:false,disconnected:false});
 await expect(control.setDisconnected(true)).rejects.toThrow();
});
it('refuses to change another company configuration',async()=>{
 const folder=await mkdtemp(path.join(tmpdir(),'ri-pos-arca-'));folders.push(folder);
 const file=path.join(folder,'appsettings.Simulation.Local.json');
 await writeFile(file,JSON.stringify({ArcaSimulation:{Enabled:true,CompanyId:'00000000-0000-0000-0000-000000000001',Disconnected:false}}));
 const control=new ArcaSimulationControl(file,company);
 await expect(control.setDisconnected(true)).rejects.toThrow();
 expect(JSON.parse(await readFile(file,'utf8')).ArcaSimulation.Disconnected).toBe(false);
});
