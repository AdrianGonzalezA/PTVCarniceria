import {readFile,writeFile,rename,rm} from 'node:fs/promises';
import {randomUUID} from 'node:crypto';
import path from 'node:path';
export interface ArcaSimulationControlState {readonly configured:boolean;readonly disconnected:boolean;}
function object(value:unknown):Record<string,unknown>{if(!value||typeof value!=='object'||Array.isArray(value))throw new Error('INVALID_ARCA_SIMULATION_CONFIG');return value as Record<string,unknown>;}
export class ArcaSimulationControl {
  private readonly file:string|undefined;
  constructor(file:string|undefined,private readonly companyId:string|undefined){this.file=file?path.resolve(file):undefined;}
  private async read():Promise<{data:Record<string,unknown>;settings:Record<string,unknown>}|null>{
    if(!this.file||!this.companyId)return null;
    if(path.basename(this.file)!=='appsettings.Simulation.Local.json')throw new Error('INVALID_ARCA_CONTROL_FILE');
    let text:string;try{text=await readFile(this.file,'utf8');}catch(error){if((error as NodeJS.ErrnoException).code==='ENOENT')return null;throw error;}
    if(Buffer.byteLength(text)>65536)throw new Error('INVALID_ARCA_SIMULATION_CONFIG');
    const data=object(JSON.parse(text));const settings=object(data['ArcaSimulation']);
    if(settings['Enabled']!==true||typeof settings['CompanyId']!=='string'||settings['CompanyId'].toLowerCase()!==this.companyId.toLowerCase())return null;
    if(typeof settings['Disconnected']!=='boolean')throw new Error('INVALID_ARCA_SIMULATION_CONFIG');
    return {data,settings};
  }
  async getState():Promise<ArcaSimulationControlState>{const config=await this.read();return {configured:!!config,disconnected:config?.settings['Disconnected']===true};}
  async setDisconnected(disconnected:boolean):Promise<ArcaSimulationControlState>{
    if(typeof disconnected!=='boolean')throw new Error('INVALID_ARCA_SWITCH');
    const config=await this.read();if(!config||!this.file)throw new Error('ARCA_CONTROL_NOT_CONFIGURED');
    config.settings['Disconnected']=disconnected;
    const temporary=this.file+'.'+randomUUID()+'.tmp';
    try{await writeFile(temporary,JSON.stringify(config.data,null,2)+'\n',{mode:0o600});await rename(temporary,this.file);}
    finally{await rm(temporary,{force:true});}
    return this.getState();
  }
}
