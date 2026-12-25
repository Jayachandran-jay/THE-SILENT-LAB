import assert from 'node:assert/strict';
import {randomInt} from 'node:crypto';
import {readdirSync,readFileSync} from 'node:fs';
import vercel from './api/verify.mjs';
import netlify from './netlify/functions/verify.mjs';
import {verify} from './server/verify.mjs';
const pin=String(randomInt(1000)).padStart(4,'0');
for(const file of readdirSync('public'))assert(!readFileSync('public/'+file,'utf8').includes(JSON.stringify(pin)));
const type='application/json',headers={'content-type':type};
assert.equal(verify('POST',type,{pin},'test',undefined),503);
assert.equal(verify('GET',type,{pin},'test',pin),405);
assert.equal(verify('POST',type,{pin:123},'test',pin),400);
assert.equal(verify("POST",type,{pin:pin+"00"},"length",pin),400);
assert.equal(verify("POST",type,{pin},"length",pin+"00"),503);
process.env.AARANYA_PIN=pin;
for(const input of [pin,'9'+pin.slice(1)]){
 const expected=input===pin?200:403;
 const body={pin:input};
 await vercel({method:'POST',headers,body},{writeHead(s,h){assert.equal(s,expected);assert.equal(h['Cache-Control'],'no-store')},end(b){assert.deepEqual(JSON.parse(b),{granted:expected===200})}});
 const res=await netlify(new Request('https://example.invalid/api/verify',{method:'POST',headers,body:JSON.stringify(body)}),{ip:'demo'});
 assert.equal(res.status,expected);
 assert.deepEqual(await res.json(),{granted:expected===200});
}
for(let i=0;i<6;i++)assert.equal(verify('POST',type,{},'limit',pin),400);
assert.equal(verify('POST',type,{pin},'limit',pin),429);
console.log('Both adapters, leading zeros, invalid input, missing secret, method, response and limit checks passed');
