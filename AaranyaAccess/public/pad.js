const el=id=>document.getElementById(id);
let pin='',busy=false;
const link=new URLSearchParams(location.hash.slice(1)).get('link')||undefined;
const paired=/^[0-9a-f]{32}$/.test(link||'');
const url=location.origin+'/'+(paired?'#link='+link:'');
if(paired)document.querySelector('header span').textContent='GAME '+link.slice(0,5).toUpperCase();
el('url').textContent=url;
el('copy').onclick=async()=>{
  try{await navigator.clipboard.writeText(url);el('copy').textContent='Copied';}
  catch{window.prompt('Copy device URL',url);}
  setTimeout(()=>el('copy').textContent='Copy URL',1600);
};
function show(msg,result=''){
  el('message').textContent=msg;
  document.body.dataset.result=result;
  const ok=result==='ok';
  el('state').textContent=ok?'VERIFIED':'LOCKED';
  el('bolt').setAttribute('d',ok?'M10 14V9a6 6 0 0 1 12 0M12 21l3 3 5-6':'M10 14V9a6 6 0 0 1 12 0v5M16 20v4');
  [...el('dots').children].forEach((dot,i)=>dot.classList.toggle('on',i<pin.length));
  el('dots').setAttribute('aria-label',pin.length+' of 4 digits entered');
  for(const key of el('keys').children)key.disabled=busy;
}
async function press(key){
  if(busy)return;
  if(key!=='Enter'){
    if(key==='Backspace')pin=pin.slice(0,-1);
    else if(pin.length<4)pin+=key;
    return show('Enter access code');
  }
  if(pin.length!==4)return show('Enter all four digits');
  busy=true;show('Verifying…');
  let ok=false,msg='Service unavailable';
  try{
    const response=await fetch('/api/verify',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({pin,link}),signal:AbortSignal.timeout(8000)});
    if(response.status===429)msg='Too many attempts. Wait a minute.';
    else if(response.status===403)msg='Incorrect code. Try again.';
    else if(response.ok)ok=(await response.json()).granted===true;
  }catch{msg='Connection failed. Try again.';}
  pin='';
  busy=ok;
  show(ok?(paired?'Approved · Return to Unity':'Access granted'):msg,ok?'ok':'bad');
  if(ok)setTimeout(()=>{busy=false;show('Enter access code');},5000);
}
for(const key of [...'123456789','Backspace','0','Enter']){
  const button=document.createElement('button');
  button.textContent=key==='Backspace'?'⌫':key;
  if(key==='Backspace')button.setAttribute('aria-label','Delete digit');
  button.onclick=()=>press(key);
  el('keys').append(button);
}
document.addEventListener('keydown',e=>{
  if(e.ctrlKey||e.altKey||e.metaKey||e.repeat)return;
  if(e.key==='Enter'&&e.target===el('copy'))return;
  if(/^\d$/.test(e.key)||['Enter','Backspace'].includes(e.key)){
    e.preventDefault();press(e.key);
  }
});
