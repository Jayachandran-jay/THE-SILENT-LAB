import {verify,headers} from '../server/verify.mjs';
import {getCache} from '@vercel/functions';

export default async function handler(req,res){
  function reply(code,granted=false){
    res.writeHead(code,headers);
    res.end(JSON.stringify({granted}));
  }
  const link=req.body?.link;
  if(link!==undefined && (typeof link!=='string'||!/^[0-9a-f]{32}$/.test(link)))return reply(400);
  const key='office-v1-'+link;
  if(req.body?.action==='status'){
    if(!link||req.method!=='POST')return reply(400);
    try{
      const expires=await getCache().get(key);
      return reply(200,typeof expires==='number' && expires>Date.now());
    }catch{return reply(503)}
  }
  const ip=req.headers['x-vercel-forwarded-for']||req.socket?.remoteAddress||'unknown';
  const status=verify(req.method,req.headers['content-type'],req.body,ip,process.env.AARANYA_PIN);
  if(status===200 && link){
    try{
      const cache=getCache();
      const expires=Date.now()+120000;
      await cache.set(key,expires,{ttl:120});
      if(await cache.get(key)!==expires)return reply(503);
    }catch{return reply(503)}
  }
  return reply(status,status===200);
}
