import {verify,headers} from '../../server/verify.mjs';
export const config={path:'/api/verify'};
export default async function handler(req,context){
  const body=await req.json().catch(()=>null);
  const status=verify(req.method,req.headers.get('content-type'),body,context.ip,process.env.AARANYA_PIN);
  return Response.json({granted:status===200},{status,headers});
}
