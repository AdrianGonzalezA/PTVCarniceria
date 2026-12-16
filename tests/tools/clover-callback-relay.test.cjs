const {test} = require('node:test');
const assert = require('node:assert/strict');
const {callbackPath,createRelay} = require('../../tools/clover-callback-relay.cjs');
test('only exact configured tenant GET callback reaches backend', () => {
 assert.equal(callbackPath('/tenants/TORITO/clover/callback?state=abc&code=private','GET',['TORITO']), '/tenants/TORITO/clover/callback?state=abc&code=private');
 for(const path of ['/api/users','/clover/callback','/tenants/PILOTO/clover/callback','/tenants/torito/clover/callback','/tenants/TORITO/clover/launch','/tenants/TORITO/api/sessions','/tenants/TORITO/api/../clover/callback','//evil.example.com/tenants/TORITO/clover/callback','/tenants/TORITO/clover/%63allback']) assert.equal(callbackPath(path,'GET',['TORITO']),null,path);
 assert.equal(callbackPath('/tenants/TORITO/clover/callback','POST',['TORITO']),null);
 assert.equal(callbackPath('/tenants/TORITO/clover/callback?'+'x'.repeat(8192),'GET',['TORITO']),null);
});
test('relay cannot choose a different upstream', () => {
 assert.throws(() => createRelay({upstream:'http://attacker.invalid',ca:'',codes:['TORITO']}));
});
test('HTTP health is identifiable and business requests are rejected without an upstream', async () => {
 const server=createRelay({upstream:'https://10.10.0.7:18444',ca:'',codes:['TORITO']});
 await new Promise(r => server.listen(0,'127.0.0.1',r));
 try {const base='http://127.0.0.1:'+server.address().port;
 assert.deepEqual(await (await fetch(base+'/clover/status')).json(),{status:'ready',relay:'ri-pos-saas',payments:false});
 assert.equal((await fetch(base+'/api/sessions')).status,404);
 assert.equal((await fetch(base+'/tenants/TORITO/clover/callback',{method:'POST'})).status,404);
 }finally {server.closeAllConnections();await new Promise(r => server.close(r));}
});
