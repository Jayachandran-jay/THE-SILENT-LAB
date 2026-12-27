using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using R = UnityEngine.Random;

[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public sealed partial class Courtyard : MonoBehaviour
{
    // Batch static geometry by surface. Collisions use independent simple volumes.
    class Surface
    {
        public Material mat;
        public Mesh baked;
        public List<V> pos=new();
        public List<Vector2> uv=new();
        public List<int> indices=new();
        public void Quad(V a,V b,V c,V d)
        {
            int n=pos.Count;
            pos.Add(a); pos.Add(b); pos.Add(c); pos.Add(d);
            Vector2 t=new(a.x*.23f+a.z*.13f,a.y*.19f+a.z*.24f);
            Vector2 u=Vector2.right*((b-a).magnitude*.31f), v=Vector2.up*((d-a).magnitude*.31f);
            uv.Add(t); uv.Add(t+u); uv.Add(t+u+v); uv.Add(t+v);
            indices.Add(n);indices.Add(n+1);indices.Add(n+2);
            indices.Add(n);indices.Add(n+2);indices.Add(n+3);
        }
        public void Bake(Transform root)
        {
            var obj=new GameObject(mat.name);
            obj.transform.SetParent(root);
            Mesh m=new(){indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            baked=m;
            m.SetVertices(pos); m.SetUVs(0,uv); m.SetTriangles(indices,0); m.RecalculateNormals();
            obj.AddComponent<MeshFilter>().sharedMesh=m;
            obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
            pos=null; uv=null; indices=null;
        }
    }
    List<Surface> surfaces=new();
    Surface wall,stone,steel,rust,green,black,red,water;
    Surface[] foliage,glass;
    static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    Surface Make(string name,string color,float gloss=.1f,string texture=null)
    {
        var s=new Surface{mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,color=C(color)}};
        s.mat.SetFloat("_Smoothness",gloss);
        if(texture!=null)s.mat.SetTexture("_BaseMap",Resources.Load<Texture2D>(texture));
        surfaces.Add(s);
        return s;
    }
    void Block(Surface s,float x,float y,float z,float w,float h,float depth,bool solid=false)
    {
        V p=new(x,y,z),a=V.right*w*.5f,b=V.up*h*.5f,c=V.forward*depth*.5f;
        s.Quad(p-a-b-c,p-a+b-c,p+a+b-c,p+a-b-c);
        s.Quad(p-a-b+c,p+a-b+c,p+a+b+c,p-a+b+c);
        s.Quad(p-a+b-c,p-a+b+c,p+a+b+c,p+a+b-c);
        s.Quad(p-a-b-c,p+a-b-c,p+a-b+c,p-a-b+c);
        s.Quad(p-a-b-c,p-a-b+c,p-a+b+c,p-a+b-c);
        s.Quad(p+a-b-c,p+a+b-c,p+a+b+c,p+a-b+c);
        if(solid) Barrier(p,new(w,h,depth));
    }
    void Barrier(V p,V size)
    {
        var col=gameObject.AddComponent<BoxCollider>();col.center=p;col.size=size;
    }
    TextMesh Label(string text,float x,float y,float z,float height,string color="E6E1CE")
    {
        var t=new GameObject(text).AddComponent<TextMesh>();
        t.transform.SetParent(transform); t.transform.position=new(x,y,z);
        t.anchor=TextAnchor.MiddleCenter;t.fontSize=96;t.characterSize=height/9.6f;
        t.color=C(color);t.text=text;return t;
    }
    // Opaque sign faces share the depth buffer with the gate and foliage.
    void Sign(string asset,float x,float y,float z,float width,float height)
    {
        Block(steel,x,y,z+.055f,width+.085f,height+.085f,.105f);
        var face=Make(asset,"FFFFFF",.22f,asset);
        V center=new(x,y,z),u=V.right*width*.5f,v=V.up*height*.5f;
        face.Quad(center-u-v,center-u+v,center+u+v,center+u-v);
        face.uv=new(){Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        if(asset=="DieselStop")return; // Adhesive label, no bolts across the letters.
        foreach(int side in new[]{-1,1})
            foreach(int end in new[]{-1,1})
                Block(steel,x+side*(width*.5f-.048f),y+end*(height*.5f-.048f),z-.005f,.022f,.022f,.016f);
    }
    void Office()
    {
        BuildVestibule();
        for(int i=-17;i<=17;i++){
            float x=i*1.22f;
            for(int j=0;j<5;j++){
                if(Abs(i)<=2 && j<3)continue;
                float y=1.46f+j*1.44f;
                var pane=glass[R.Range(0,glass.Length)];
                bool broken=R.value<.09f || (j==4 && (i==-3 || i==2)) || (i==4 && j==2);
                if(broken)BrokenPane(x,y,pane);
                else Block(pane,x,y,19.39f,1.21f,1.43f,.12f);
                Block(steel,x,y-.72f,19.28f,1.22f,.05f,.1f);
                Block(steel,x-.61f,y,19.28f,.054f,1.44f,.1f);
            }
        }
        for(int i=-3;i<=3;i++)if(i!=0)Block(wall,i*6.1f,5,19.13f,.46f,10,.54f);
        Block(wall,0,9.45f,19,22,3.1f,1);
        Block(stone,0,11,19,22.2f,.16f,1.14f);
        Sign("AaranyaFacade",0,9.43f,18.37f,11,2.40625f);
        Block(wall,-9,6,18.8f,3.8f,12,2,true);
        Block(glass[0],-9,6,17.77f,2.6f,11,.1f);
        for(int j=1;j<8;j++)Block(steel,-9,j*1.5f,17.65f,2.7f,.08f,.12f);
        for(int i=0;i<4;i++){
            float h=.18f*(i+1);
            Block(stone,0,h/2,16+i*.42f,9,h,.42f,true);
        }
        Block(stone,0,.36f,18.47f,9,.72f,2.02f,true);
        Block(wall,0,4.54f,17.7f,10,.42f,4.1f);
        Block(steel,0,4.37f,15.61f,10,.06f,.1f);
        Block(black,0,3.94f,19.19f,6,.76f,.25f,true);
        for(int i=-1;i<=1;i+=2){
            Block(wall,i*3.68f,2.52f,16.83f,.6f,3.6f,.63f,true);
            Block(wall,i*2,2.52f,19,1,3.6f,.42f,true);
            Block(black,i*2.25f,2.13f,19.31f,1.5f,2.82f,.12f,true);
            BuildSlider(i);
        }
        // Glass-front reader with a recessed status strip and proximity sensor.
        Block(steel,2,2.14f,18.735f,.78f,.49f,.095f);
        Block(black,2,2.14f,18.667f,.76f,.47f,.057f);
        Block(red,2,2.357f,18.632f,.085f,.009f,.008f);
        BuildReader();
        readerLight=Lamp(new(2,2.4f,18.36f),Color.red,.58f,1.15f);
        Block(red,0,4.28f,17.8f,1.2f,.04f,.08f);
        canopyLight=Lamp(new(0,4,17.7f),C("FF663A"),3,5);
    }
    static float Rand(float a,float b)=>R.Range(a,b);
    void Leaf(V p,V axis,float width,Surface s)
    {
        V side=V.Cross(axis,R.onUnitSphere).normalized*width;
        s.Quad(p,p+axis*.44f+side,p+axis,p+axis*.44f-side);
    }
    void Bush(V p,float radius,int count)
    {
        for(int j=0;j<count;j++){
            V a=R.insideUnitSphere*radius;
            Leaf(p+a,a.normalized*Rand(.13f,.42f)*radius,.09f*radius,foliage[R.Range(0,4)]);
        }
    }
    void Grounds()
    {
        var asphalt=Make("Rain soaked drive","494950",.58f,"concrete_floor_02");
        var earth=Make("Verge","484632",.15f,"concrete_floor_02");
        Block(asphalt,0,-.15f,11,34,.3f,26,true);
        for(int i=-1;i<=1;i+=2){
            Block(earth,i*13,0,9,14,.04f,22);
            Block(wall,i*17,1.6f,6,.42f,3.2f,28,true);
            Block(stone,i*17,3.23f,6,.54f,.15f,28);
            Block(wall,i*11,1.5f,-2,13,3,.5f,true);
            if(i>0)Block(wall,i*4.4f,1.85f,-2,1,3.7f,1,true);
            if(i>0)Block(stone,i*4.4f,3.74f,-2,1.22f,.18f,1.22f);
            for(int j=0;j<=24;j++)Block(rust,i*3.86f,1.42f,-2+j*.16f,.055f,2.66f,.055f);
            foreach(float h in new[]{.24f,1.18f,2.65f})Block(steel,i*3.86f,h,-.08f,.12f,.13f,4);
            Barrier(new(i*3.86f,1.4f,-.08f),new(.13f,2.8f,4));
            for(int j=0;j<8;j++){
                float x=i*Rand(9,16),z=-4+j*3;
                if(i>0&&z>=11)x=Max(15.9f,x);
                Block(rust,x,3,z,.52f,6,.53f,true);
                for(int k=0;k<6;k++){
                    V b=new(x,4,z),a=new(Rand(-2,2),Rand(2,5),Rand(-2,2));
                    Leaf(b,a,.23f,rust);
                    Bush(b+a,2.2f,570);
                }
            }
            for(int j=0;j<95;j++){
                V site=new(i*Rand(6,16),.2f,Rand(-2,19));
                if(i>0&&site.z>9&&site.x<15.4f)site.z=Rand(5,9);
                Bush(site,Rand(.45f,1.2f),175);
            }
            for(int j=0;j<1800;j++){
                V p=new(i*Rand(4.4f,11),.025f,Rand(-2,19));
                if(i>0&&p.z>10&&p.z<17&&p.x<15.4f)continue;
                RegisterGrass(p);
                for(int k=0;k<8;k++)Leaf(p,new(Rand(-.16f,.16f),Rand(.1f,.45f),Rand(-.16f,.16f)),.018f,foliage[k%4]);
            }
        }
        // Place the signs on the approach side, outside the gate swing.
        Block(wall,-5.28f,1.55f,-2.06f,2.72f,3.1f,1.08f,true);
        Block(stone,-5.28f,3.16f,-2.06f,2.8f,.14f,1.2f);
        Sign("AaranyaGate",-5.28f,1.77f,-2.72f,2.36f,1.77f);
        foreach(float x in new[]{4.15f,6.84f})
            Block(steel,x,1.22f,-2.69f,.105f,2.54f,.12f,true);
        Sign("AaranyaDirectory",5.495f,1.65f,-2.85f,3.04f,1.52f);
        Barrier(new(5.495f,1.65f,-2.79f),new(3.12f,1.6f,.12f));
        for(int i=0;i<220;i++){
            float x=Rand(-16,16),z=Abs(x)<=11?18.33f:19.06f;
            float h=Abs(x)<=11?11:10;
            int length=(int)((.16f+Pow(PerlinNoise(x*.42f+11,1),3)*6)*Rand(6,33));
            for(int j=0;j<length && h>1;j++){
                h-=.095f;x+=Rand(-.06f,.06f);
                if(Abs(x)<5.86f && h<10.99f && h>7.96f)break;
                V p=new(x,h,z);
                Leaf(p,V.up*.2f,.017f,rust);
                for(int k=0;k<5;k++)Leaf(p,new(Rand(-.24f,.24f),Rand(-.29f,.06f),Rand(-.19f,0)),.075f,foliage[R.Range(0,4)]);
            }
        }
        for(int i=0;i<46;i++){
            V p=new(Rand(-5,5),.006f,Rand(-1,15));
            float size=Rand(.15f,1.25f);
            for(int j=0;j<32;j++){
                V Edge(float t)=>p+new V(Cos(t),0,Sin(t)*.62f)*size*(.6f+PerlinNoise(Cos(t)*4,Sin(t)*4));
                water.Quad(p,Edge(j*PI/16),Edge((j+1)*PI/16),p);
            }
        }
        for(int j=0;j<1800;j++){
            V p=new(Rand(-7,7),.028f,Rand(-2,16));
            Leaf(p,new(Rand(-.14f,.14f),.015f,Rand(-.14f,.14f)),.038f,j%3==0?rust:foliage[3]);
        }
    }
    Light Lamp(V p,Color color,float power,float radius)
    {
        var l=new GameObject("Lamp").AddComponent<Light>();
        l.transform.position=p;l.transform.SetParent(transform);
        l.type=LightType.Point;l.color=color;l.intensity=power;l.range=radius;
        return l;
    }
    [SerializeField] GameObject investigator;
    [SerializeField] Texture2D shirt, pants, shoes;
#if UNITY_EDITOR
    // An already-open scene may have been deserialized before these fields existed.
    public void ResolveInvestigator()
    {
        const string root="Assets/Models/Characters/Arjun_K/";
        if(!investigator) investigator=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(root+"Arjun_K_Final.fbx");
        Texture2D Clothing(string part)=>UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(
            root+"Textures/Arjun_"+part+"_BaseColor.png");
        if(!shirt) shirt=Clothing("Shirt");
        if(!pants) pants=Clothing("Pants");
        if(!shoes) shoes=Clothing("Shoes");
    }
#endif
    FieldKit kit;
    float previousPitch;
    bool returnView;
    CharacterController player;
    Camera cam;
    Light torch;
    const float LampDuration=1.1f,LampClick=.55f;
    float lampTime=LampDuration;
    bool SwitchingLamp=>lampTime<LampDuration;
    float yaw,pitch=-9,step,started,moveSpeed;
    int movementFrame=-1;
    bool panel,near;
    Texture2D clouds;
    void CloudCover()
    {
        // A continuous overcast sky above the perimeter, fading into the distance.
        clouds=new Texture2D(512,512,TextureFormat.RGB24,true);
        Color[] pixels=new Color[512*512];
        for(int y=0;y<512;y++)for(int x=0;x<512;x++){
            float f=0;
            for(int i=1;i<=32;i*=2)
                f+=PerlinNoise(x*i*.012f,y*i*.019f)/Pow(i,.85f);
            pixels[y*512+x]=Color.Lerp(C("49586A"),C("C3C8D1"),f-.48f);
        }
        clouds.SetPixels(pixels);clouds.Apply(true,true);
        var sky=new Surface{mat=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="Storm ceiling"}};
        surfaces.Add(sky);
        weatherSky=sky.mat;
        sky.mat.SetTexture("_BaseMap",clouds);
        sky.Quad(new(-90,26,-90),new(90,26,-90),new(90,26,90),new(-90,26,90));
        sky.uv=new(){Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
        sky.Bake(transform);
    }
    void EnterCourtyard()
    {
        var state=R.state;R.InitState(88761);
        wall=Make("Aged plaster","ADA99E",.18f,"plastered_wall_02");
        stone=Make("Concrete","847F76",.36f,"concrete_floor_02");
        steel=Make("Iron","282A2B",.55f);
        rust=Make("Oxide","624636",.32f,"concrete_floor_02");
        green=Make("Enamel","193C33",.34f,"plastered_wall_02");
        black=Make("Shadow","080A0E");
        water=Make("Standing water","212830",.98f);
        water.mat.SetFloat("_Metallic",.62f);
        red=Make("Emergency","FF3415");
        red.mat.EnableKeyword("_EMISSION");red.mat.SetColor("_EmissionColor",Color.red*4);
        glass=new[]{Make("Smoked","101A21",.84f),Make("Dust","283639",.72f,"plastered_wall_02"),Make("Tint","1A282F",.91f)};
        foliage=new[]{Make("Moss","273524"),Make("Laurel","40502D"),Make("Fern","54603A"),Make("Dry","736039")};
        foreach(var s in foliage)s.mat.SetFloat("_Cull",0);
        rust.mat.SetFloat("_Cull",0);
        Office(); Grounds(); Roadside(); Weathering(); SettledDust(); FloatingDust(); ParkCoupe(); BuildInterior(); PlaceSheet(); BuildGenerator(); WeatherBay(); FarmBelt(); NurseryHall();
        foreach(var s in surfaces)s.Bake(transform);
        R.state=state;
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogDensity=.016f;RenderSettings.fogColor=C("778492");
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=C("9AAAC0");RenderSettings.ambientEquatorColor=C("777F8B");
        RenderSettings.ambientGroundColor=C("48433F");
        foreach(var l in FindObjectsByType<Light>())
            if(l.type==LightType.Directional){
                daylight=l;
                l.transform.rotation=Quaternion.Euler(38,34,0);l.intensity=.86f;l.color=C("DFE8FF");
                l.shadows=LightShadows.Soft;
            }
        CloudCover();
        var probe=new GameObject("Wet yard reflections").AddComponent<ReflectionProbe>();
        probe.transform.position=new(0,1.8f,10);probe.size=new(42,24,42);
        probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        probe.refreshMode=UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
        probe.boxProjection=true;probe.resolution=256;probe.RenderProbe();
        cam=Camera.main;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=RenderSettings.fogColor;
        cam.nearClipPlane=.035f;cam.fieldOfView=66;
        player=new GameObject("Investigator").AddComponent<CharacterController>();
        player.height=1.8f;player.radius=.31f;player.center=V.up*.9f;player.stepOffset=.32f;player.skinWidth=.035f;
        player.transform.position=new(0,.06f,0);
        cam.transform.SetParent(player.transform,false);cam.transform.localPosition=V.up*1.64f;
        torch=Lamp(V.zero,C("FFF3D9"),68,29);
        torch.transform.SetParent(cam.transform,false);torch.transform.localPosition=new(0,.075f,.14f);
        torch.type=LightType.Spot;torch.spotAngle=46;torch.innerSpotAngle=24;torch.shadowNearPlane=.32f;torch.shadows=LightShadows.Soft;
        kit=player.gameObject.AddComponent<FieldKit>();
        kit.workstationKeys=deskKeys;
#if UNITY_EDITOR
        ResolveInvestigator();
#endif
        if(investigator) kit.Setup(investigator,shirt,pants,shoes);
        else Debug.LogWarning("Aaranya: Arjun_K_Final.fbx could not be loaded. Check the character import.",this);
        kit.FitHeadlamp();
        StartAudio();
        PrepareTracks();
        torch.enabled=false;started=Time.time;Capture(true);
    }
    void Capture(bool active){
        Cursor.lockState=active?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!active;
    }
    void OnDisable(){if(ending)AudioListener.volume=preEndingVolume;Time.timeScale=1;AudioListener.pause=false;EndConsole();StopPairing();Capture(false);}
    // Script reloads discard the procedural mesh, rig and reader lookup tables.
    // Never drive a previous version of the generated scene with a new controller.
    bool NeedsRestart => !opening && player && (pads.Count!=12 || !readerDisplay || pulse==null || !lever || !readerCanvas);
    void Update()
    {
        if(opening)return;
        if(NeedsRestart){Capture(false);return;}
        var k=Keyboard.current;var mouse=Mouse.current;
        if(k==null||mouse==null||!Application.isFocused)return;
        if(paused){
            if(k.escapeKey.wasPressedThisFrame){if(selectedPoint>=0)selectedPoint=-1;else if(choosingPoint)choosingPoint=false;else if(confirmReset)confirmReset=false;else PauseChapter(false);}
            return;
        }
        if(credits)return;
        ChapterTick();
        if(ending||credits){
            pitch=MoveTowards(pitch,14,Time.deltaTime*92);
            cam.transform.localRotation=Quaternion.Euler(pitch,0,0);
            return;
        }
        if(tryingHatch||pressingStop)return;
        if(operating){LeverInput(k,mouse);return;}
        if(leverView>0)return;
        if(activeShell!=null){ConsoleKeys(k);return;}
        if(panel){ReadPad(k);return;}
        if(reading){
            if(k.rKey.wasPressedThisFrame||k.escapeKey.wasPressedThisFrame)ReadSheet(false);
            return;
        }
        if(readBlend>0)return;
        if(k.escapeKey.wasPressedThisFrame){if(kit.inspect)kit.inspect=false;else PauseChapter(true);return;}
        if(Cursor.lockState!=CursorLockMode.Locked){
            if(mouse.leftButton.wasPressedThisFrame)Capture(true);
            return;
        }
        if(!SwitchingLamp && k.fKey.wasPressedThisFrame && deskView==0 && lapView==0 && readerZoom==0)
            lampTime=0;
        if(!SwitchingLamp){
            if(powered&&ByStop()&&k.eKey.wasPressedThisFrame){pressingStop=true;stopElapsed=0;return;}
            if(ByLever()&&k.eKey.wasPressedThisFrame){operating=true;kit.inspect=false;Capture(false);return;}
            if(powered&&near&&!unlocked&&k.eKey.wasPressedThisFrame){OpenPad();return;}
            if(k.eKey.wasPressedThisFrame&&CanCollect()){
                hasHammer=true;hammer.gameObject.SetActive(false);pickupTime=Time.time;
                gear.PlayOneShot(latch,.32f);return;
            }
            if(k.eKey.wasPressedThisFrame&&FacingHatch()){TryHatch();return;}
            if(!kit.inspect&&AtDesk()&&k.rKey.wasPressedThisFrame){ReadSheet(true);return;}
            if(powered&&!kit.inspect&&AtDesk()&&k.eKey.wasPressedThisFrame){BeginConsole(k,true);return;}
            if(kit.inspect&&(k.tKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame)){BeginConsole(k,false);return;}
            if(k.lKey.wasPressedThisFrame){
                if(!kit.inspect&&!returnView)previousPitch=pitch;
                kit.inspect=!kit.inspect;
                returnView=true;
            }
        }
        var delta=mouse.delta.ReadValue();
        yaw+=delta.x*.095f;
        if(kit.inspect)pitch=MoveTowards(pitch,13,Time.deltaTime*130);
        else if(returnView&&Abs(delta.y)<1){
            pitch=MoveTowards(pitch,previousPitch,Time.deltaTime*130);
            returnView=pitch!=previousPitch;
        }else{
            returnView=false;
            pitch=Clamp(pitch-delta.y*.095f,-85,89);
        }
        player.transform.rotation=Quaternion.Euler(0,yaw,0);
        cam.transform.localRotation=Quaternion.Euler(pitch,0,0);
        V dir=new((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
        if(movementFrame!=Time.frameCount-1)moveSpeed=0;
        movementFrame=Time.frameCount;
        float targetSpeed=k.leftShiftKey.isPressed&&!kit.inspect?5f:2.65f;
        moveSpeed=dir.sqrMagnitude==0?0:MoveTowards(moveSpeed,targetSpeed,Time.deltaTime*18f);
        player.SimpleMove(player.transform.TransformDirection(dir.normalized)*moveSpeed);
        step=kit.AdvanceGait();
        cam.transform.localRotation*=Quaternion.Euler(0,0,-.72f*Sin(step)*kit.Sprint);
        // Lean over the chest when looking down, keeping the feet in view.
        float lean=SmoothStep(0,1,InverseLerp(25,88,pitch));
        cam.transform.localPosition=new V(0,1.64f-.035f*lean,.085f*lean)+kit.HeadMotion(step);
        near=V.Distance(cam.transform.position,new(2,2.1f,18.6f))<2.2f && player.transform.position.z<19;
    }
    void LateUpdate(){
        if(!kit || NeedsRestart||paused||credits)return;
        if(opening){kit.Pose(pitch,false,false,false);return;}
        kit.Pose(pitch,panel,near,unlocked);
        UpdateDisplays();
        if(movementFrame==Time.frameCount && lapView==0 && deskView==0)cam.fieldOfView+=4f*kit.Sprint;
        UpdateReader();
        UpdateLever();
        if(pressingStop)AnimateStop();
        LeanOverSheet();
        MovementAudio();
        FadeTracks();
        UpdateInterior();
        ClimateTick();
        if(SwitchingLamp){
            float previous=lampTime;
            lampTime=Min(LampDuration,lampTime+Time.deltaTime);
            if(previous<LampClick && lampTime>=LampClick){
                torch.enabled=!torch.enabled;
                gear.PlayOneShot(switchClick,.38f);
            }
        }
        kit.HeadlampPose(torch,cam.transform,lampTime/LampDuration);
    }
    void OnGUI()
    {
        if(title||paused||ending||credits){DrawChapter();return;}
        if(opening){DrawOpening();return;}
        if(NeedsRestart){
            GUI.Box(new Rect(Screen.width/2-215,Screen.height/2-50,430,100),
                "Scripts changed during play. Restart to rebuild the courtyard.");
#if UNITY_EDITOR
            if(GUI.Button(new Rect(Screen.width/2-105,Screen.height/2,210,34),"Restart courtyard")){
                var path=gameObject.scene.path;
                UnityEditor.EditorApplication.delayCall+=()=>{
                    if(UnityEditor.EditorApplication.isPlaying)
                        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path,
                            new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
                };
            }
#endif
            return;
        }
        if(tryingHatch||pressingStop)return;
        if(activeShell!=null||deskView>0||lapView>0)return;
        if(panel||readerZoom>0||reading||readBlend>0)return;
        float w=Screen.width,h=Screen.height;
        GUI.color=new Color(1,1,1,operating || reading || (kit && kit.inspect) ? 0 : .72f); GUI.DrawTexture(new Rect(w/2-1,h/2-1,3,3),Texture2D.whiteTexture);
        GUI.color=Color.white;
        if(noticePoint>=0&&Time.time<checkpointNotice)
            GUI.Box(new Rect(18,18,260,32),"Checkpoint saved  /  "+locations[noticePoint]);
        string msg=operating?(starting?"Generator starting…":$"Drag down or hold S     /     {RoundToInt(pull*100)}%     /     Esc   Cancel"):
            Time.time-hatchAttempt<4.9f?(hatchBroken?"H-02    /    Lock broken. Hatch open.":"Locked. The padlock holds."):
            Time.time-pickupTime<2?"Maintenance hammer collected":
            CanCollect()?"E    Take maintenance hammer":
            powered&&ByStop()?"E    Press generator stop button":
            !hatchBroken&&Time.time<hatchNotice?(signal.ReadyForHatch?"H-02    /    Basement access confirmed    /    Sealed":"H-02    /    Verify R23 beacon on SEC-01 first"):
            Time.time<powerNotice?"Power restored    /    Main office reader online":
            Time.time<grantUntil?"ACCESS GRANTED     /     Main office":
            Cursor.lockState!=CursorLockMode.Locked?"Click to resume":
            FacingHatch()&&hasHammer&&!signal.ReadyForHatch?"H-02    /    Verify R23 beacon on SEC-01 first":
            FacingHatch()&&hasHammer&&player.transform.position.z>HatchCentre.z-1.06f?"Step back off the lid to swing":
            FacingHatch()?(hasHammer?"E    Break padlock with hammer":"E    Try opening hatch"):
            !powered&&AtDesk()?"R    Read maintenance record     /     Computer offline":
            AtDesk()&&!kit.inspect?"R    Lean in / out     /     E    Use computer":
            kit.inspect&&signal.Linked?"T    Site telemetry     /     L    Close laptop":
            kit.inspect&&signal.Read?"T    Offline terminal     /     L    Close laptop":
            kit.inspect?"T    Local terminal      /      L    Close laptop":
            ByLever()?"E    Grip generator lever":
            near&&!powered?"Access reader offline    /    Restore power":
            near&&!unlocked?"E    Open keypad":
            Time.time-started<9&&!powered?"Restore power    /    Search the grounds    /    F   Headlamp":"";
        if(msg=="")return;
        float width=Min(w,740),height=52;
        Rect bounds=new((w-width)/2,h-82,width,height);
        GUI.color=new Color(.025f,.055f,.06f,.94f);GUI.DrawTexture(bounds,Texture2D.whiteTexture);
        GUI.color=C("DAECE9");
        GUI.Label(bounds,msg,new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=16,wordWrap=true});
    }
    void OnDestroy(){
        ReleaseMenu();
        foreach(var s in surfaces){Destroy(s.baked);Destroy(s.mat);}
        ReleaseFeeds();
        Destroy(readerShape);Destroy(readerMask);
        Destroy(recordPaper);
        ReleaseTitle();
        ReleaseClimate();
        Destroy(sole);Destroy(treadInk);
        Destroy(bayMoss);Destroy(baySand);Destroy(clouds);Destroy(residue);Destroy(mote);Destroy(airborne);
    }
}
