import { PNG } from 'pngjs';
export interface ReceiptBranding {readonly displayName:string;readonly printLogoDataUrl:string|null;readonly address:string|null;readonly phone:string|null;}
const prefix='data:image/png;base64,';
function pngBytes(value:string):Buffer{
 if(!value.startsWith(prefix)||value.length>prefix.length+1398104||!/^data:image\/png;base64,[A-Za-z0-9+/]+={0,2}$/.test(value))throw new Error('INVALID_COMPANY_LOGO');
 const b=Buffer.from(value.slice(prefix.length),'base64');
 if(b.length<45||b.length>1048576||!b.subarray(0,8).equals(Buffer.from([137,80,78,71,13,10,26,10]))||
 b.toString('ascii',12,16)!=='IHDR'||b.readUInt32BE(16)<1||b.readUInt32BE(16)>2048||b.readUInt32BE(20)<1||b.readUInt32BE(20)>2048)throw new Error('INVALID_COMPANY_LOGO');
 return b;
}
function text(value:unknown,max:number,required=false):string|null{
 if(value==null&&!required)return null;
 if(typeof value!=='string'||value.length>max||/[\u0000-\u001f\u007f]/.test(value)||required&&!value.trim())throw new Error('INVALID_COMPANY_BRANDING');
 return value.trim()||null;
}
export function validateReceiptBranding(value:unknown):ReceiptBranding|undefined{
 if(value==null)return undefined;if(typeof value!=='object'||Array.isArray(value))throw new Error('INVALID_COMPANY_BRANDING');
 const p=value as Record<string,unknown>,logo=p['printLogoDataUrl'];
 if(logo!=null){if(typeof logo!=='string')throw new Error('INVALID_COMPANY_LOGO');PNG.sync.read(pngBytes(logo),{checkCRC:true});}
 return {displayName:text(p['displayName'],200,true)!,printLogoDataUrl:logo as string|null??null,address:text(p['address'],300),phone:text(p['phone'],40)};
}
const escape=(s:string)=>s.replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]??c));
export function brandingHtml(brand:ReceiptBranding|undefined):string{
 if(!brand)return '';const valid=validateReceiptBranding(brand)!;
 return '<section class="receipt-company" style="text-align:center;margin-bottom:4mm">'+
 (valid.printLogoDataUrl?'<img src="'+valid.printLogoDataUrl+'" alt="" style="max-width:50mm;max-height:28mm;object-fit:contain" />':'')+
 '<div style="font-size:13pt;font-weight:bold">'+escape(valid.displayName)+'</div>'+
 (valid.address?'<div>'+escape(valid.address)+'</div>':'')+(valid.phone?'<div>'+escape(valid.phone)+'</div>':'')+'</section>';
}
/** GS v 0, scaled proportionally and composited on white for monochrome thermal paper. */
export function thermalLogo(value:string,maximumWidth:384|576):Buffer{
 const image=PNG.sync.read(pngBytes(value),{checkCRC:true}),scale=Math.min(1,maximumWidth/image.width,192/image.height);
 const width=Math.max(1,Math.floor(image.width*scale)),height=Math.max(1,Math.floor(image.height*scale)),bytesPerRow=Math.ceil(width/8);
 const raster=Buffer.alloc(bytesPerRow*height);
 for(let y=0;y<height;y++)for(let x=0;x<width;x++){
  const i=(Math.min(image.height-1,Math.floor(y/scale))*image.width+Math.min(image.width-1,Math.floor(x/scale)))*4;
  const alpha=image.data[i+3]!/255,gray=(image.data[i]!*0.299+image.data[i+1]!*0.587+image.data[i+2]!*0.114)*alpha+255*(1-alpha);
  if(gray<176)raster[y*bytesPerRow+(x>>3)]!|=0x80>>(x%8);
 }
 return Buffer.concat([Buffer.from([29,118,48,0,bytesPerRow&255,bytesPerRow>>8,height&255,height>>8]),raster]);
}
