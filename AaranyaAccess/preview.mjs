import {createServer} from 'node:http';
import {readFileSync} from 'node:fs';
import {randomInt} from 'node:crypto';
import handler from './api/verify.mjs';
process.env.AARANYA_PIN=String(randomInt(10000)).padStart(4,'0');
const files=new Map([['/',['index.html','text/html']],['/style.css',['style.css','text/css']],['/pad.js',['pad.js','text/javascript']]]);
createServer(async(req,res)=>{
 if(req.url==='/api/verify'){
   let body='';
   for await(const chunk of req){body+=chunk;if(body.length>256){res.writeHead(413);return res.end();}}
   try{req.body=JSON.parse(body)}catch{req.body=null}
   return handler(req,res);
 }
 const file=files.get(req.url.split("?")[0]);
 if(!file){res.writeHead(404);return res.end()}
 res.writeHead(200,{'Content-Type':file[1]+'; charset=utf-8'});
 res.end(readFileSync(new URL('./public/'+file[0],import.meta.url)));
}).listen(4173,'127.0.0.1',()=>console.log('Local preview http://127.0.0.1:4173  Temporary test PIN',process.env.AARANYA_PIN));
