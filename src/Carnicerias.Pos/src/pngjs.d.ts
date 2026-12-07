declare module 'pngjs' {
 export class PNG {
  constructor(options?:{width?:number;height?:number});width:number;height:number;data:Buffer;
  static sync:{read(data:Buffer,options?:{checkCRC?:boolean}):{width:number;height:number;data:Buffer};
   write(image:{width:number;height:number;data:Buffer}):Buffer};
 }
}
