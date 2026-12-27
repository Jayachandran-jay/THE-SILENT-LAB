using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public class Enquiry : MonoBehaviour {
 Mesh cloak,face;
 Vector3[] clothPoints=new Vector3[17*21],baseFace,expression;
 Vector2[] portrait;
 void MakeCloak(){
  var obj=Root("Wind coat",agent,new V(0,1.4f,.155f));
  cloak=new Mesh();var indices=new List<int>();
  for(int j=1;j<=20;j++)for(int i=1;i<=16;i++){
   int n=j*17+i;
   indices.AddRange(new[]{n-18,n-17,n,n-18,n,n-1,n,n-17,n-18,n-1,n,n-18});
  }
  cloak.vertices=clothPoints;cloak.SetTriangles(indices,0);
  obj.gameObject.AddComponent<MeshFilter>().sharedMesh=cloak;
  obj.gameObject.AddComponent<MeshRenderer>().sharedMaterial=coat;
 }
 void Wind(){
  for(int j=0;j<=20;j++)for(int i=0;i<=16;i++){
   float u=j*.05f,v=i/8f-1,w=Sin(t*7-u*5+v*3);
   clothPoints[j*17+i]=new V(v*(.19f+.105f*u)+u*u*(.135f+.065f*w),-u*(1.03f+.052f*w),.09f*Sin(PI*u)+.038f*Sin(v*14)+u*u*(.24f+.12f*w));
  }
  cloak.vertices=clothPoints;cloak.RecalculateNormals();cloak.RecalculateBounds();
 }
 void Eyes(float amount){
  for(int i=0;i<baseFace.Length;i++){
   float x=portrait[i].x*180,y=(1-portrait[i].y)*175-80;
   float dx=Min(Abs(x-75),Abs(x-119));
   expression[i]=baseFace[i]+V.up*(amount*y*.00165f*Exp(-dx*dx/175-y*y/55));
  }
  face.vertices=expression;
 }
 Camera cam;
 AudioSource track;
 Transform agent,chief,gate,other,phone,craft,folder;
 Transform[] limbs=new Transform[8];
 Material iron,coat,white,wood,skin,glass,amber,cyan,stone,black;
 string caption="";
 float t;
 Material Mat(string hex,float glow=0){
  ColorUtility.TryParseHtmlString("#"+hex,out Color c);
  var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
  m.color=c;m.SetFloat("_Smoothness",.34f);
  if(glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*glow);}
  return m;
 }
 Transform Root(string name,Transform parent,V p){
  var r=new GameObject(name).transform;r.SetParent(parent,false);r.localPosition=p;return r;
 }
 Transform Part(Transform parent, Material m,V p,V s,bool round=false){
  var o=GameObject.CreatePrimitive(round?PrimitiveType.Sphere:PrimitiveType.Cube);
  Destroy(o.GetComponent<Collider>());o.GetComponent<Renderer>().sharedMaterial=m;
  var r=o.transform;r.SetParent(parent,false);r.localPosition=p;r.localScale=s;return r;
 }
 void Lamp(Transform parent,V p,Color c,float power,float range){
  var l=Root("Practical",parent,p).gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.intensity=power;l.range=range;
 }
 // Front-facing portrait projection. Rings run from crown to chin.
 void Head(Transform parent,bool cm){
  var h=Root("Head",parent,new V(0,1.66f,0));
  var mat=Mat("ffffff");mat.mainTexture=Resources.Load<Texture2D>(cm?"Minister":"Agent");
  float[] left=cm?new float[]{65,36,16,8,10,22,27,33,48,69}:new float[]{86,51,28,18,24,34,40,48,66,92};
  float[] right=cm?new float[]{69,95,115,125,115,113,110,102,92,75}:new float[]{90,118,129,136,132,133,130,124,114,96};
  var points=new List<V>();var uv=new List<Vector2>();var ids=new List<int>();
  for(int j=0;j<=72;j++)for(int i=0;i<=64;i++){
   int k=Min(8,j/8);float f=j/8f-k,y=j/72f,a=(i/64f-.5f)*PI;
   float l=Lerp(left[k],left[k+1],f),r=Lerp(right[k],right[k+1],f);
   float x=Sin(a),b=Pow(Max(0,Sin(PI*y)),.38f);
   float nose=Exp(-110*(x-.1f)*(x-.1f)-110*(y-.635f)*(y-.635f));
   points.Add(new V(x*(r-l)*.00078f,.14f-.28f*y,-.118f*b*Cos(a)-.023f*nose));
   uv.Add(new Vector2(Lerp(l,r,(x+1)/2)/(cm?166:180),1-(4+y*(cm?148:156))/(cm?167f:175f)));
   int n=points.Count-1;if(i*j>0)ids.AddRange(new[]{n-66,n-65,n,n-66,n,n-1});
  }
  var mesh=new Mesh();mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(ids,0);mesh.RecalculateNormals();
  if(!cm){face=mesh;baseFace=mesh.vertices;expression=mesh.vertices;portrait=mesh.uv;}
  h.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;h.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
  Part(h,black,new V(0,.023f,.044f),new V(.176f,.236f,.159f),true);
 }
 Transform Person(bool cm){
  var p=Root(cm?"Chief Minister":"Ironcult-03",transform,V.zero);Head(p,cm);
  var cloth=cm?white:coat;
  Part(p,skin,new V(0,1.49f,0),new V(.133f,.22f,.13f),true);
  Part(p,cloth,new V(0,1.19f,0),new V(.455f,.65f,.285f),true);
  Part(p,cloth,new V(0,1.34f,0),new V(.505f,.285f,.26f),true);
  Part(p,black,new V(0,.945f,0),new V(.386f,.21f,.26f),true);
  if(!cm)Part(p,coat,new V(0,1.205f,.16f),new V(.37f,.54f,.24f),true);
  for(int i=0;i<2;i++){
   int s=i*2-1;
   Part(p,cloth,new V(s*.064f,1.439f,-.095f),new V(.08f,.119f,.044f)).localEulerAngles=new V(0,0,s*30);
   var arm=limbs[(cm?4:0)+i]=Root("Shoulder",p,new V(s*.224f,1.367f,0));
   Part(arm,cloth,new V(0,-.145f,0),new V(.151f,.405f,.16f),true);
   var elbow=Root("Elbow",arm,new V(0,-.315f,0));elbow.localEulerAngles=new V(17,0,0);
   Part(elbow,cm?skin:cloth,new V(0,-.128f,0),new V(.117f,.33f,.126f),true);
   Part(elbow,cm?skin:black,new V(0,-.327f,0),new V(.094f,.18f,.122f),true);
   if(i==1&&!cm)Part(elbow,wood,new V(.044f,-.319f,0),new V(.009f,.073f,.013f)).localEulerAngles=new V(37,0,0);
   var leg=Root("Hip",p,new V(s*.104f,.933f,0));limbs[(cm?6:2)+i]=leg;
   Part(leg,black,new V(0,-.215f,0),new V(.203f,.56f,.22f),true);
   var knee=Root("Knee",leg,new V(0,-.446f,0));
   Part(knee,black,new V(0,-.195f,0),new V(.16f,.516f,.17f),true);
   Part(knee,iron,new V(0,-.415f,-.05f),new V(.171f,.147f,.308f),true);
  }
  return p;
 }
 void Start(){
  cam=Camera.main;cam.nearClipPlane=.012f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.038f,.064f,.095f);
  RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.39f,.42f,.49f);
  iron=Mat("37404a");coat=Mat("434039");white=Mat("f4eee3");wood=Mat("865036");skin=Mat("a05f41");glass=Mat("315364");amber=Mat("ff983f",2);cyan=Mat("66ddee",1);stone=Mat("626770");black=Mat("181a22");
  agent=Person(false);chief=Person(true);MakeCloak();
  chief.position=new V(20,0,0);
  var room=Root("Coimbatore",transform,V.zero);
  Part(room,wood,new V(0,1,1),new V(8,5,.2f));
  Part(room,white,new V(0,.48f,0),new V(2.4f,.24f,1.8f));
  Part(room,white,new V(.63f,.625f,0),new V(.76f,.24f,.6f),true);
  Part(room,wood,new V(1.45f,.34f,0),new V(.7f,.68f,.72f));
  phone=Part(room,black,new V(1.45f,.701f,0),new V(.128f,.022f,.245f));
  Part(phone,cyan,new V(0,.51f,0),new V(.91f,.04f,.94f));
  Lamp(room,new V(1.38f,1,-.37f),Color.cyan,1,3);
  var office=Root("Secretariat",transform,new V(20,0,0));
  Part(office,wood,new V(0,1.4f,.95f),new V(12,5,.2f));
  for(int i=-12;i<=12;i++)Part(office,coat,new V(i*.38f,1,.83f),new V(.016f,4,.04f));
  Part(office,wood,new V(0,.87f,-.81f),new V(3,.13f,.93f));
  folder=Part(office,white,new V(.15f,.954f,-.66f),new V(.36f,.028f,.265f));
  for(int i=0;i<3;i++)Part(office,new[]{Mat("ef8219"),white,Mat("16813c")}[i],new V(-.68f,1.347f-i*.076f,-.68f),new V(.36f,.076f,.009f));
  Part(office,amber,new V(-.862f,1.17f,-.68f),new V(.008f,.48f,.009f));
  Part(office,glass,new V(-.68f,1.27f,-.69f),new V(.066f,.066f,.01f),true);
  Lamp(office,new V(1,2,-1),new Color(1,.71f,.43f),5,5);
  var gov=Root("Secretariat exterior",transform,new V(100,0,0));
  Part(gov,stone,new V(0,-.12f,0),new V(24,.24f,20));
  Part(gov,white,new V(0,3,3),new V(24,6,3));
  Part(gov,black,new V(0,1.6f,1.48f),new V(2.3f,3.2f,.14f));
  for(int i=-5;i<=5;i++)if(i!=0){
   Part(gov,glass,new V(i*1.8f,3.7f,1.45f),new V(1,3,.2f));
   Part(gov,iron,new V(i*1.8f,2.7f,.28f),new V(.49f,5.4f,.5f));
  }
  Part(gov,white,new V(0,5.6f,.66f),new V(20,.65f,2.8f));
  Campus(40,false);Campus(80,true);
  var lab=Root("Sublevel",transform,new V(60,0,0));
  Part(lab,iron,new V(0,-.1f,0),new V(15,.2f,20));
  for(int i=-4;i<=4;i++){
   Part(lab,black,new V(i*1.8f,1.5f,2),new V(1.76f,4,.6f));
   for(int j=0;j<16;j++)Part(lab,j%5==0?amber:cyan,new V(i*1.8f+.4f,.2f+j*.17f,1.68f),new V(.19f,.025f,.04f));
  }
  craft=Root("Object",lab,V.zero);
  Part(craft,iron,V.zero,new V(3.4f,.45f,3.4f),true);Part(craft,glass,new V(0,.2f,0),new V(1.7f,.72f,1.7f),true);
  Part(craft,cyan,new V(0,-.087f,0),new V(3.22f,.15f,3.22f),true);
  Lamp(lab,new V(0,2,-1),Color.cyan,6,5);
  track=gameObject.AddComponent<AudioSource>();track.clip=Resources.Load<AudioClip>("EnquiryScore");track.Play();Tick();
 }
 void Campus(float x,bool ruined){
  var p=Root(ruined?"After":"Before",transform,new V(x,0,0));
  Part(p,stone,new V(0,-.11f,0),new V(24,.2f,30));
  for(int i=-6;i<=6;i++)for(int j=0;j<5;j++){
   if(ruined&&((i+7)*7+j*3)%11<j)continue;
   var bay=Root("Bay",p,new V(i*1.65f,1+j*2,7));
   if(ruined&&j>2)bay.localEulerAngles=new V(0,0,i*3);
   Part(bay,ruined?black:glass,V.zero,new V(1.61f,2,3));
   Part(bay,ruined?stone:white,new V(0,.88f,-1.57f),new V(1.66f,.24f,.21f));
   Part(bay,iron,new V(.76f,0,-1.52f),new V(.09f,2,.1f));
   if(ruined&&i*j%7==2)Part(bay,amber,new V(0,-.65f,-1.55f),new V(.81f,.034f,.03f));
  }
  var sign=Root("Name",p,new V(0,3.12f,5.25f)).gameObject.AddComponent<TextMesh>();
  sign.anchor=TextAnchor.MiddleCenter;sign.fontSize=90;sign.characterSize=.039f;sign.text="AARANYA   /   RESEARCH SYSTEMS";
  var leaf=Mat("488451");
  for(int i=-1;i<=1;i+=2){
   for(int j=0;j<6;j++){
    float h=ruined?1.3f+(j*7%5)*.54f:3.6f;
    Part(p,stone,new V(i*3.8f,h/2,3-j*2),new V(.72f,h,.72f));
    for(int k=0;k<3;k++)Part(p,stone,new V(i*3.8f,h+k*.13f,3-j*2),new V(.83f+k*.13f,.126f,.83f+k*.13f));
   }
   if(!ruined){
    for(int j=0;j<40;j++)Part(p,leaf,new V(i*(1.6f+j%4*.45f),.3f,4-j/4),new V(.59f,.76f,.64f),true);
    continue;
   }
   var g=Root("Hinge",p,new V(i*2,0,0));if(i<0)gate=g;else other=g;
   for(int j=0;j<=14;j++)Part(g,iron,new V(-i*j/7f,1.25f,0),new V(.041f,2.5f,.055f));
   foreach(float y in new[]{.15f,1.32f,2.38f})Part(g,iron,new V(-i,y,0),new V(2,.095f,.08f));
   for(int j=0;j<55;j++)Part(p,j%2==0?stone:iron,new V(i*(2.1f+3*Abs(Sin(j*13))),.1f,5-12*Abs(Cos(j*17))),new V(.65f,.3f,.48f)).localEulerAngles=new V(j*17,j*79,j*31);
  }
  if(ruined)Lamp(p,new V(-1,2,-2),new Color(.35f,.64f,1),6,6);
 }
 void Shot(V from,V at,float lens,string text=""){
  cam.transform.position=from;cam.transform.LookAt(at);cam.fieldOfView=lens;caption=text;
 }
 void Pose(V pos,float yaw,float step=0){
  agent.position=pos;agent.eulerAngles=new V(0,yaw,0);
  for(int i=0;i<2;i++){
   float swing=(i==0?1:-1)*step;
   limbs[i].localEulerAngles=new V(-18*swing,0,0);
   limbs[i+2].localEulerAngles=new V(25*swing,0,0);
   limbs[i+2].GetChild(1).localEulerAngles=new V(-29*Max(0,-swing),0,0);
  }
 }
 void Update(){if(track.isPlaying){t=track.time;Tick();}else t=48;}
 void Tick(){
  float u;
  agent.Find("Wind coat").gameObject.SetActive(t>=38);
  if(t>=38)Wind();
  Eyes(t<2?1-SmoothStep(0,1,(t-.48f)/.91f):t>=41?SmoothStep(0,.67f,(t-41.6f)/1.2f):0);
  cam.rect=new Rect(0,0,1,1);
  if(t<5){
   Pose(new V(-1,.76f,0),0);agent.rotation=Quaternion.Euler(0,0,-90)*Quaternion.Euler(0,90,0);
   phone.localPosition=new V(1.45f+.003f*Sin(t*95),.701f,0);
   if(t<2.4f)Shot(new V(.66f,1.41f-.06f*t,-.035f),new V(.66f,.76f,0),17);
   else Shot(new V(1.45f,1.18f,-.21f),phone.position,34,"CM OFFICE    /    Ironcult-03, report to the Secretariat. Come alone.");
  }else if(t<9){
   u=(t-5)/4;Pose(new V(100,0,-6+5*u),180,Sin(t*7));
   Shot(new V(102,1.25f,-9+5*u),agent.position+new V(0,1,1),37,"CHENNAI    /    09:20");
  }else if(t<16||t>=30&&t<35){
   Pose(new V(20.16f,0,-1.68f),180);
   chief.GetChild(0).localEulerAngles=new V(3*Sin(t*3),-5+4*Cos(t*2),0);
   limbs[5].localEulerAngles=new V(40+12*Sin(t*3),0,0);
   folder.localPosition=new V(.15f,.954f,-.66f-.4f*SmoothStep(0,1,(t-31)/2));
   Shot(new V(20.47f,1.61f,-2.3f+.07f*Sin(t)),new V(20,1.47f,0),25,
    t<12?"VIJAY    /    We trusted Aaranya.":t<16?"They told us their research would save our rice fields.":"Ironcult-03, recover the files. Find out who got out alive.");
  }else if(t<21){
   Shot(new V(35+t-16,2.5f,-8),new V(40,2,4),43,"A few files leaked. We let them explain each one away.");
  }else if(t<30){
   u=t-21;craft.localPosition=new V(0,1.22f+.15f*Sin(t*2),0);craft.localEulerAngles=new V(6,t*22,9);
   Shot(new V(60+3*Sin(u*.47f),1.8f+.8f*Cos(u),-4),craft.position,34,u<3?"Then we found the hangar underneath the greenhouse.":u<6?"Alien specimens. Payments to a cell in Pakistan.":"One name on every shipment. Doctor Doom.");
  }else if(t<38){
   Shot(new V(75+t-35,4,-9),new V(80,3,5),39,"Last night the building collapsed. We still don't know why.");
  }else if(t<41){
   u=t-38;Pose(new V(80.21f,.023f*Abs(Sin(u*PI*2)),-4.48f+1.3f*u),180,Sin(u*PI*2));
   Shot(new V(82.5f-.32f*u,1.06f,-7+u),agent.position+new V(0,1,.62f),36);
  }else if(t<44){
   Pose(new V(80.21f,0,-.58f),180);
   Shot(new V(80.23f,1.682f,-.116f-.042f*(t-41)),new V(80.21f,1.67f,-.58f),13);
  }else{
   u=SmoothStep(0,1,(t-44.7f)/3.2f);Pose(new V(80.21f,0,-.58f+.69f*u),180);
   limbs[1].localEulerAngles=new V(80*Clamp01((t-44)*2),0,0);
   gate.localEulerAngles=new V(0,-76*u,0);other.localEulerAngles=new V(0,76*u,0);
   if(t<45.6f)Shot(new V(79.51f,1.53f,-.42f),new V(80,1.34f,0),29);
   else Shot(new V(80.86f,1.5f,-3+u),new V(80,1.45f,3),43);
  }
 }
 void OnGUI(){
  float w=Screen.width,h=Screen.height,b=Max(0,(h-w/2.39f)/2),side=Max(0,(w-h*2.39f)/2);
  if(t<1.7f)b=Lerp(h/2,b,SmoothStep(0,1,(t-.22f)/1.45f));
  void Dark(Rect r){GUI.color=Color.black;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
  Dark(new Rect(0,0,w,b));Dark(new Rect(0,h-b,w,b));Dark(new Rect(0,0,side,h));Dark(new Rect(w-side,0,side,h));
  bool title=t>=5&&t<7.4f;
  if(t>=47.94f||title)Dark(new Rect(0,0,w,h));
  if(t>=47.94f)return;
  var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=(int)(Min(w,h*2.39f)*(title?.057f:.019f)),wordWrap=true};
  var area=new Rect(side,h*(title?.42f:.82f)-b*.75f+(title?b*.75f:0),w-side*2,h*.16f);
  string text=title?"E N Q U I R Y":caption;
  style.normal.textColor=Color.black;area.y+=2;GUI.Label(area,text,style);area.y-=2;style.normal.textColor=Color.white;GUI.Label(area,text,style);
 }
}
