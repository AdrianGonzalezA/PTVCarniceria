const {test}=require('node:test');const assert=require('node:assert/strict');const {validate,readyProbe}=require('../../tools/clover/cloud-probe.cjs');
const merchant='PBZBS7GECFJS1';
function fake(init){let listener;const calls=[];return {calls,addCloverConnectorListener(l){listener=l;},initializeConnection(){init(listener);},showMessage(text){calls.push(['message',text]);},showWelcomeScreen(){calls.push(['welcome']);},dispose(){calls.push(['dispose']);},sale(){throw Error('Probe must never request payments');}};}
test('expected merchant readiness sends only a test message and disposes once',async()=>{
 const c=fake(l=>{l.onDeviceConnected();l.onDeviceReady({getMerchantID:()=>merchant});l.onDeviceReady({getMerchantID:()=>merchant});});const r=await readyProbe(c,merchant,{}, {timeoutMs:1000,readyDelayMs:0});
 assert.equal(r.status,'ready');assert.equal(r.payments,false);assert.equal(c.calls.filter(x=>x[0]==='message').length,1);assert.equal(c.calls.filter(x=>x[0]==='dispose').length,1);
});
test('connected without device ready is not accepted',async()=>{const c=fake(l=>l.onDeviceConnected());const r=await readyProbe(c,merchant,{}, {timeoutMs:10});assert.equal(r.status,'not_ready');assert.equal(r.ready,false);assert.deepEqual(c.calls,[['dispose']]);});
test('another merchant never receives the message',async()=>{const c=fake(l=>l.onDeviceReady({getMerchantID:()=> 'OTHER'}));assert.equal((await readyProbe(c,merchant)).status,'merchant_mismatch');assert.deepEqual(c.calls,[['dispose']]);});
test('error details are not copied to result',async()=>{const c=fake(l=>l.onDeviceError({message:'private-token'}));const r=await readyProbe(c,merchant);assert.equal(r.status,'device_error');assert.ok(!JSON.stringify(r).includes('private-token'));});
test('config rejects a RAID for another application',()=>{const input={clientId:'M4M8RHAJWQ3H2',merchantId:merchant,deviceId:'fb025418-3d72-1943-d310-5076ebe79b9c',raid:'HWCMN9R9PCEJG.M4M8RHAJWQ3H2',accessToken:'private-token'};assert.equal(validate(input),input);assert.throws(()=>validate({...input,raid:'HWCMN9R9PCEJG.PBZBS7GECFJS1'}));assert.throws(()=>validate({...input,accessToken:'bad token'}));});
