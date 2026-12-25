import {timingSafeEqual} from 'node:crypto';

export const headers = {'Content-Type':'application/json','Cache-Control':'no-store'};
const buckets = new Map();
export function verify(method,type,body,ip,secret) {
  if(method!=='POST') return 405;
  if(!/^application\/json(?:;|$)/i.test(type||'')) return 415;
  if(!/^[0-9]{4}$/.test(secret||'')) return 503;
  const now=Date.now();
  if(buckets.size>=4096) {
    for(const [k,b] of buckets) if(b.until<=now) buckets.delete(k);
    if(buckets.size>=4096&&!buckets.has(ip)) return 429;
  }
  let b=buckets.get(ip);
  if(!b||b.until<=now) {
    b={count:0,until:now+60000};
    buckets.set(ip,b);
  }
  if(++b.count>6) return 429;
  const pin=body?.pin;
  if(typeof pin!=='string'||!/^\d{4}$/.test(pin))return 400;
  return timingSafeEqual(Buffer.from(pin),Buffer.from(secret)) ? 200 : 403;
}
