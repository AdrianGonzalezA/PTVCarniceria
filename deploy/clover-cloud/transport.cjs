function destination(raw,protocol){const u=new URL(raw);if(u.protocol!==protocol||u.username||u.password||(u.port&&u.port!=='443')||!(u.hostname==='clover.com'||u.hostname.endsWith('.clover.com')))throw Error('INVALID_DESTINATION');return u;}
class Xhr {
 constructor(){this.headers={};this.readyState=0;this.status=0;this.responseText='';}
 open(method,url){if(!['GET','POST','OPTIONS'].includes(method))throw Error('INVALID_METHOD');this.method=method;this.url=destination(url,'https:');}
 setRequestHeader(k,v){this.headers[k]=v;}
 getResponseHeader(k){return this.responseHeaders?.get(k)||null;}
 async send(body){try{const response=await fetch(this.url,{method:this.method,headers:this.headers,body,redirect:'error',signal:AbortSignal.timeout(15000)});this.status=response.status;this.responseHeaders=response.headers;let size=0;const chunks=[];for await(const chunk of response.body){size+=chunk.length;if(size>65536)throw Error('OVERSIZE');chunks.push(chunk);}this.responseText=Buffer.concat(chunks).toString('utf8');}catch{this.status=0;this.responseText='';}this.readyState=4;this.onreadystatechange?.();}
}

module.exports={destination,Xhr};
