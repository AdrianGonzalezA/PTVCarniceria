import {contextBridge,ipcRenderer} from 'electron';
contextBridge.exposeInMainWorld('activation',Object.freeze({defaults:()=>ipcRenderer.invoke('pos-activation:defaults'),activate:(value:unknown)=>ipcRenderer.invoke('pos-activation:activate',value)}));
