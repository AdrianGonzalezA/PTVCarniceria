// Sandbox readiness probe only: never requests a payment or forces an existing connection.
function validate(input) {
 if(!input || !/^[A-Z0-9]{13}$/.test(input.clientId) || !/^[A-Z0-9]{13}$/.test(input.merchantId) || !/^[A-Za-z0-9_-]{1,100}$/.test(input.deviceId) || !/^[A-Z0-9]{13}[.][A-Z0-9]{13}$/.test(input.raid) || !input.raid.endsWith('.'+input.clientId) || typeof input.accessToken!=='string' || !input.accessToken.length || input.accessToken.length>4096 || /\s/.test(input.accessToken))throw Error('INVALID_PROBE_INPUT');
 return input;
}
function readyProbe(connector, merchantId, baseListener={}, {timeoutMs=30000,readyDelayMs=2000}={}) {
 return new Promise(resolve=>{
  let settled=false,connected=false,ready=false,messageSent=false,delay;
  const finish=status=>{if(settled)return;settled=true;clearTimeout(timer);clearTimeout(delay);try{connector.dispose();}catch{}resolve({status,connected,ready:status==='ready',messageSent,payments:false});};
  const timer=setTimeout(()=>finish('not_ready'),timeoutMs);
  const listener=Object.assign({},baseListener,{
   onDeviceConnected(){connected=true;},
   onDeviceDisconnected(){finish('disconnected');},
   onDeviceError(){finish('device_error');},
   onDeviceReady(info){
    if(settled||ready)return;
    connected=true;
    if(typeof info?.getMerchantID!=='function'||info.getMerchantID()!==merchantId){finish('merchant_mismatch');return;}
    ready=true;
    try{connector.showMessage('RI POS - Prueba de conexion sin cobro');messageSent=true;delay=setTimeout(()=>{try{connector.showWelcomeScreen();}catch{}finish('ready');},readyDelayMs);}catch{finish('device_error');}
   }
  });
  try{connector.addCloverConnectorListener(listener);connector.initializeConnection();}catch{finish('initialization_failed');}
 });
}
module.exports={validate,readyProbe};
