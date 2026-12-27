using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public sealed partial class Courtyard
{
    Surface plaster,tile,trim,wood,paper,darkGlass,phosphor,fault,offline;
    AudioSource outsideSound;
    readonly List<(Light lamp,Material tube,float power,float offset)> failures=new();
    readonly List<(Camera camera,RenderTexture texture)> feeds=new();
    float nextFeed,previousInside=-1;
    readonly Color fluorescent=C("C5E0DF");
    readonly Color skyOutside=C("9AAAC0"), horizonOutside=C("777F8B"), groundOutside=C("48433F");
    void BuildInterior(){
        plaster=Make("Smoke stained render","797971",.12f,"plastered_wall_02");
        tile=Make("Scuffed terrazzo","646767",.36f,"concrete_floor_02");
        trim=Make("Hospital green enamel","263F3D",.29f,"plastered_wall_02");
        wood=Make("Desk laminate","8A7864",.31f,"OfficeVeneer");
        paper=Make("Old files","CBC1A4",.12f,"plastered_wall_02");
        darkGlass=Make("Dead LCD","080D12",.26f);
        phosphor=Glow("Backup circuit","70D7C7",1.45f);
        fault=Glow("Fault indicators","FF622B",1.7f);
        offline=Make("Disconnected feeds","FFFFFF",.16f,"Offline");
        offline.mat.EnableKeyword("_EMISSION");
        offline.mat.SetTexture("_EmissionMap",Resources.Load<Texture2D>("Offline"));
        offline.mat.SetColor("_EmissionColor",Color.white*.76f);
        // All heights use the existing 0.72 m door threshold.
        SlabAroundHatch(tile,.56f,34.75f,20,.32f,20.5f);
        Block(plaster,0,3.79f,34.75f,20,.38f,20.5f,true);
        Block(plaster,0,2.16f,44.96f,20,2.88f,.16f,true);
        for(int i=-9;i<=9;i++){
            if(i==8){
                Block(steel,i,.721f,32.655f,.009f,.002f,16.31f);
                Block(steel,i,.721f,43.855f,.009f,.002f,2.29f);
            }else Block(steel,i,.721f,34.75f,.009f,.002f,20.5f);
            Block(steel,i,3.59f,34.75f,.019f,.02f,20.5f);
        }
        for(int i=25;i<45;i++){
            if(i==41||i==42){
                Block(steel,-1.23f,.721f,i,17.54f,.002f,.009f);
                Block(steel,9.48f,.721f,i,1.04f,.002f,.009f);
            }
            else Block(steel,0,.721f,i,20,.002f,.009f);
            Block(steel,0,3.59f,i,20,.02f,.018f);
        }
        for(int side=-1;side<=1;side+=2){
            Block(plaster,side*10,2.16f,34.75f,.16f,2.88f,20.5f,true);
            Block(plaster,side*7,2.16f,24.56f,6,2.88f,.12f,true);
            Block(plaster,side*6,2.16f,31.1f,8,2.88f,.15f,true);
            Block(plaster,side*5.55f,2.16f,37.8f,8.9f,2.88f,.19f,true);
            Block(steel,side*1.1f,1.93f,37.8f,.11f,2.42f,.25f);
            Block(trim,side*2.7f,2.16f,41.6f,.21f,2.88f,1.3f,true);
            for(int row=0;row<2;row++){
                float start=row==0?24.5f:31.1f,end=row==0?31.1f:37.8f;
                float entry=start+2.36f;
                Partition(side,start,entry-.98f);
                Partition(side,entry+.98f,end);
                Block(plaster,side*2,3.32f,entry,.19f,.56f,2);
                foreach(int edge in new[]{-1,1})
                    Block(steel,side*2,1.89f,entry+edge*.98f,.24f,2.34f,.065f);
                Sign("OfficePlate"+(row*2+(side+1)/2),side*1.42f,3.09f,entry-.9f,1.42f,.237f);
                Block(steel,side*1.81f,3.38f,entry-.85f,.04f,.42f,.04f);
                Workstation(side*4.46f,start+4.64f,true);
                Workstation(side*7.72f,start+4.86f,row==0);
                Cabinet(side*8.7f,start+.55f);
                Cabinet(side*7.7f,start+.55f);
                Fixture(side*5.3f,entry+.65f,row==0?2.4f:1.25f,side<0||row==1);
                Scatter(side*5.6f,entry+.64f,3.1f,2.36f,52);
                if(row==0)FallenDisplay(side*5.9f,entry);
                else CableDrop(side*6.52f,entry+.7f);
            }
            for(int j=0;j<3;j++)
                Branch(new(side*(1.59f+j*.105f),3.43f,24.7f),new(side*(1.59f+j*.105f),3.43f,37.7f),.04f,j==1?rust:steel);
        }
        Block(plaster,0,3.36f,37.8f,2.2f,.48f,.2f);
        Sign("OfficePlate4",0,3.353f,37.57f,2.08f,.347f);
        Block(phosphor,0,3.10f,37.66f,2.15f,.025f,.08f);
        Fixture(0,25.1f,2.3f,false);
        Fixture(0,30.6f,3.3f,true);
        Fixture(0,36.6f,1.95f,false);
        Lamp(new(1.65f,2.68f,32.1f),C("FF5029"),1.4f,3);
        Block(fault,1.87f,2.68f,32.1f,.12f,.16f,.27f);
        CableDrop(-1.22f,29.9f);
        Scatter(0,31,1.85f,6.3f,96);
        AgeOffices();
        SecurityRoom();
        ServiceHatch();
        DrainStation();
        ResearchBay();
        FieldDetails();
        HangPortrait("VijayDesk",-5.95f,2.59f,31.025f,1.13f);
        HangPortrait("VijayOffice",5.75f,2.58f,37.705f,.65f);
    }

    void HangPortrait(string asset,float x,float y,float wallZ,float width){
        var photo=Make(asset,"FBF6EA",.31f,asset);
        var texture=photo.mat.mainTexture;
        if(!texture)return;
        float height=width*texture.height/texture.width;
        // Raised wooden surround with a recessed cream mount.
        Block(wood,x,y,wallZ-.034f,width+.19f,height+.19f,.07f);
        Block(paper,x,y,wallZ-.072f,width+.106f,height+.106f,.009f);
        foreach(int side in new[]{-1,1}){
            Block(wood,x+side*(width/2+.076f),y,wallZ-.083f,.044f,height+.196f,.032f);
            Block(wood,x,y+side*(height/2+.076f),wallZ-.083f,width+.108f,.044f,.032f);
        }
        V p=new(x,y,wallZ-.08f),u=V.right*width*.5f,v=V.up*height*.5f;
        photo.Quad(p-u-v,p-u+v,p+u+v,p+u-v);
        photo.uv=new(){Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
    }
    Surface Glow(string title,string tint,float strength){
        var s=Make(title,tint);
        s.mat.EnableKeyword("_EMISSION");s.mat.SetColor("_EmissionColor",C(tint)*strength);
        return s;
    }
    void Partition(int side,float a,float b){
        float z=(a+b)*.5f;
        Block(plaster,side*2,2.16f,z,.16f,2.88f,b-a,true);
        Block(trim,side*2,1.22f,z,.177f,1,b-a);
        Block(steel,side*2,.78f,z,.19f,.12f,b-a);
        Block(wood,side*2,1.75f,z,.198f,.043f,b-a);
    }
    void Fixture(float x,float z,float power,bool unstable){
        Block(steel,x,3.55f,z,1.38f,.074f,.35f);
        var light=Lamp(new(x,3.33f,z),C("C5E0DF"),power,4.4f);
        var tube=unstable?Glow("Failing fluorescent","C5E0DF",1):phosphor;
        if(unstable)failures.Add((light,tube.mat,power,x*.81f+z));
        for(int i=-1;i<=1;i+=2)Block(tube,x,3.50f,z+i*.083f,1.23f,.028f,.042f);
    }
    void CableDrop(float x,float z){
        V At(float t)=>new(x+.62f*t,3.56f-1.1f*Sin(t*PI)-.2f*t,z+.24f*Sin(t*5));
        Block(black,x+.32f,3.568f,z,.94f,.04f,.91f);
        for(int i=0;i<14;i++)Branch(At(i/14f),At((i+1)/14f),.014f,black);
        Branch(new(x,3.56f,z),new(x+.25f,2.62f,z-.18f),.016f,rust);
    }
    void Cabinet(float x,float z){
        Block(trim,x,1.46f,z,.89f,1.48f,.57f,true);
        for(int i=0;i<4;i++){
            float y=.92f+i*.35f,d=i==2?.27f:.03f;
            Block(steel,x,y,z+.28f+d/2,.82f,.32f,d);
            Block(stone,x,y+.04f,z+.3f+d,.23f,.04f,.05f);
            if(i==2)for(int k=0;k<8;k++)Block(paper,x,y+.16f,z+.31f+k*.026f,.67f,.095f,.013f);
        }
    }
    void Workstation(float x,float z,bool broken){
        Block(wood,x,1.47f,z,2.01f,.068f,.86f,true);
        for(int i=-1;i<=1;i+=2)Block(steel,x+i*.89f,1.08f,z,.065f,.72f,.73f,true);
        Block(black,x+.6f,1.02f,z,.27f,.59f,.56f,true);
        for(int i=0;i<6;i++)Block(steel,x+.6f,.84f+i*.029f,z-.29f,.19f,.012f,.02f);
        Block(steel,x,1.53f,z+.14f,.32f,.05f,.22f);
        Block(steel,x,1.67f,z+.17f,.06f,.29f,.06f);
        Block(black,x,1.91f,z+.1f,.79f,.47f,.075f);
        Block(darkGlass,x,1.91f,z+.056f,.74f,.417f,.02f);
        Block(black,x,1.52f,z-.21f,.53f,.03f,.17f);
        for(int row=0;row<5;row++)for(int k=0;k<16;k++)
            if(z>40 && !broken)DeskKey(row,k,x,z);
            else Block(steel,x+(k-7.5f)*.031f,1.54f,z-.27f+row*.03f,.026f,.013f,.025f);
        Block(steel,x+.41f,1.53f,z-.2f,.07f,.055f,.12f);
        Block(paper,x-.72f,1.536f,z+.08f,.34f,.06f,.41f);
        Block(trim,x-.72f,1.571f,z+.08f,.36f,.012f,.42f);
        if(broken){
            V centre=new(x-.081f,1.96f,z+.04f);
            for(int i=0;i<12;i++){
                V v=new(Cos(i*.524f),Sin(i*.524f),0);
                V p=centre+v*Rand(.04f,.083f);
                Branch(centre,p,.0037f,stone);
                Branch(p,p+v*Rand(.038f,.071f)+V.right*Rand(-.026f,.026f),.0021f,stone);
            }
            Block(fault,x+.32f,1.69f,z+.05f,.019f,.006f,.015f);
        }else if(z<40)Panel(offline,x,1.91f,z+.04f,.73f);
        float cx=x-(z>40&&!broken?1.07f:.41f),cz=z-1.16f;
        Block(steel,cx,.94f,cz,.08f,.4f,.08f);
        Block(black,cx,1.16f,cz,.51f,.11f,.48f);
        Block(black,cx,1.47f,cz-.21f,.51f,.55f,.09f);
        Barrier(new(cx,1.22f,cz),new(.51f,1,.51f));
        for(int j=0;j<5;j++)Branch(new(cx,.81f,cz),new(cx+.29f*Sin(j*1.257f),.755f,cz+.29f*Cos(j*1.257f)),.026f,steel);
    }
    void Scatter(float x,float z,float w,float d,int count){
        for(int j=0;j<count;j++){
            V p=new(x+Rand(-w,w),Rand(.725f,.733f),z+Rand(-d,d));
            float angle=Rand(0,6.28f);
            V a=new V(Cos(angle),0,Sin(angle)),b=V.Cross(a,V.up);
            if(j%4==0){
                a*=.105f;b*=.148f;
                paper.Quad(p-a-b,p-a+b,p+a+b+V.up*.009f,p+a-b);
                for(int k=0;k<4;k++){
                    V q=p+b*(.6f-.24f*k)+V.up*.004f;
                    steel.Quad(q-a*.7f,q-a*.7f+b*.045f,q+a*.49f+b*.045f,q+a*.49f);
                }
            }else{
                a*=Rand(.026f,.12f);b*=Rand(.035f,.083f);
                var s=j%2==0?stone:glass[1];
                s.Quad(p-a,p+b+V.up*.016f,p+a,p-a);
            }
        }
    }
    void FallenDisplay(float x,float z){
        Block(black,x,.778f,z,.74f,.11f,.45f);
        Block(darkGlass,x,.84f,z,.69f,.015f,.4f);
        Branch(new(x,.85f,z),new(x+.3f,.856f,z+.18f),.005f,stone);
        Branch(new(x,.85f,z),new(x-.32f,.856f,z-.12f),.005f,stone);
        Block(steel,x+.28f,.78f,z+.45f,.19f,.12f,.32f);
        for(int j=0;j<15;j++){
            V Point(float t)=>new(x+.64f*t,.746f,z+.53f+.35f*Sin(t*5));
            Branch(Point(j/15f),Point((j+1)/15f),.012f,black);
        }
    }
    void Panel(Surface surface,float x,float y,float z,float width){
        V p=new(x,y,z),a=V.right*width*.5f,b=V.up*width*.28125f;
        int n=surface.uv.Count;
        surface.Quad(p-a-b,p-a+b,p+a+b,p+a-b);
        surface.uv[n]=Vector2.zero;surface.uv[n+1]=Vector2.up;
        surface.uv[n+2]=Vector2.one;surface.uv[n+3]=Vector2.right;
    }
    Surface Feed(string title,V position,V direction){
        var rt=new RenderTexture(480,270,24){name=title};
        var c=new GameObject(title).AddComponent<Camera>();
        c.enabled=false;c.transform.SetParent(transform,false);
        c.transform.position=position;c.transform.rotation=Quaternion.Euler(direction);
        c.targetTexture=rt;c.fieldOfView=68;c.nearClipPlane=.14f;c.farClipPlane=42;
        c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=C("59696D");
        c.allowHDR=false;c.allowMSAA=false;c.depth=-5;
        feeds.Add((c,rt));
        var s=Glow(title,"98DCD0",1.55f);
        s.mat.SetTexture("_EmissionMap",rt);
        s.mat.color=Color.black;
        return s;
    }
    void SecurityRoom(){
        var yard=Feed("CAM 01  Gate",new(-3.2f,4.06f,15.55f),new(15,168,0));
        var hall=Feed("CAM 02  Corridor",new(1.41f,3.26f,37.34f),new(13,190,0));
        Block(trim,0,2.19f,44.73f,7.6f,2.82f,.24f);
        for(int i=-2;i<=2;i++)for(int j=0;j<3;j++){
            float x=i*1.43f,y=1.35f+j*.844f;
            Block(black,x,y,44.5f,1.41f,.832f,.15f);
            var signal=j==1&&i==-1?yard:j==1&&i==1?hall:(i+j)%3==0?offline:darkGlass;
            Panel(signal,x,y,44.415f,1.35f);
            Block(signal==yard||signal==hall?phosphor:fault,x+.624f,y-.398f,44.41f,.028f,.011f,.016f);
        }
        Workstation(-1.06f,42.42f,false);
        Workstation(1.06f,42.42f,true);
        Lamp(new(-1.06f,2.48f,41.84f),C("B1E3D8"),.94f,1.55f);
        Lamp(new(0,2.65f,43.46f),C("5FC7EA"),3.25f,5);
        Lamp(new(0,3.1f,39.66f),C("77AFB9"),1.14f,4);
        Scatter(0,41,4.6f,2.3f,46);
        for(int side=-1;side<=1;side+=2){
            Fixture(6.7f*side,40.2f,1.45f,side>0);
            for(int i=0;i<5;i++){
                float x=side*(4.49f+i*.99f);
                Block(steel,x,1.94f,43.84f,.96f,2.44f,1.04f,true);
                for(int j=0;j<14;j++){
                    float y=.91f+j*.155f;
                    Block(black,x,y,43.3f,.86f,.14f,.073f);
                    Block(trim,x-.12f,y,43.25f,.45f,.076f,.028f);
                    for(int k=0;k<3;k++)
                        Block((i+j+k)%5==0?fault:k==0?pulse:phosphor,x+.26f+k*.04f,y,43.254f,.019f,.009f,.024f);
                }
            }
        }
    }
    static readonly V HatchCentre=new(8.25f,.72f,41.76f);
    void ServiceHatch(){
        var brick=Make("Salt stained masonry","786553",.09f,"plastered_wall_02");
        var faded=Make("Lime wash","968674",.1f,"concrete_floor_02");
        var plate=Make("Worn hatch steel","494F4D",.32f,"concrete_floor_02");
        void Part(Surface s,float x,float y,float z,float w,float h,float d,bool solid=false)
            =>Block(s,HatchCentre.x+x,HatchCentre.y+y,HatchCentre.z+z,w,h,d,solid);
        // Three masonry cheeks surround a recessed lid. Leave the front open.
        hatchLid=new GameObject("H-02 hinged lid").transform;
        hatchLid.SetParent(transform,false);
        hatchLid.position=HatchCentre+new V(0,.09f,.925f);
        void Lid(Surface mat,float x,float y,float z,float w,float h,float d){
            FixturePiece(hatchLid,mat,new V(x,y-.09f,z-.925f),new V(w,h,d));
        }
        Part(stone,0,.65f,1.22f,2.12f,1.3f,.18f,true);
        for(int side=-1;side<=1;side+=2){
            Part(stone,side*.98f,.65f,0,.18f,1.3f,2.3f,true);
            Part(faded,side*.98f,1.33f,0,.24f,.065f,2.32f);
            for(int row=0;row<10;row++){
                float y=.065f+.13f*row;
                for(int j=0;j<=8;j++){
                    bool half=(row%2==1)&&(j==0||j==8);
                    if(row%2==0&&j==8)continue;
                    float index=half?(j==0?.25f:7.75f):j+(row%2==0?.5f:0);
                    var finish=(row*13+j*7+side)%5==0?faded:brick;
                    Part(finish,side*.978f,y,(index-4)*.2875f,.214f,.119f,(half?.14375f:.2875f)-.009f);
                    if(side==1)Part(finish,(index-4)*.22f,y,1.205f,(half?.11f:.22f)-.009f,.119f,.2f);
                }
            }
            Part(rust,side*.78f,.084f,0,.15f,.16f,2.16f,true);
            Part(steel,0,.08f,side*1.015f,1.42f,.16f,.13f,true);
            for(int j=-3;j<=3;j++)Part(black,side*.78f,.17f,j*.298f,.036f,.016f,.035f);
            Part(steel,side*.45f,.154f,.88f,.12f,.036f,.32f);
            Part(rust,side*.45f,.19f,.96f,.25f,.07f,.074f);
            Lid(black,side*.16f,.17f,-.68f,.046f,.09f,.055f);
        }
        ShaftPreview();
        Lid(plate,0,.09f,0,1.37f,.082f,1.85f);
        Barrier(HatchCentre+V.up*.042f,new V(1.37f,.084f,1.85f));
        for(int j=-2;j<=2;j++)Lid(steel,0,.134f,j*.293f,1.31f,.008f,.018f);
        Lid(rust,0,.215f,-.68f,.37f,.044f,.05f);
        for(int i=0;i<7;i++)
            Part(wood,0,.106f+i*.164f,1.064f,1.72f,.158f,.082f);
        Sign("HatchPlate",8.25f,1.53f,42.722f,1.48f,.3392f);
        // Hasp bridges the lid and fixed front sill.
        Lid(rust,0,.174f,-.93f,.115f,.029f,.27f);
        Part(steel,0,.237f,-.936f,.028f,.112f,.048f);
        var brass=Make("H-02 tarnished brass","BC873D",.39f);
        padlock=new GameObject("H-02 padlock").transform;
        padlock.SetParent(transform,false);
        padlock.position=HatchCentre+new V(0,.292f,-.936f);
        void LockPart(Surface finish,float x,float y,float z,float w,float h,float d){
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.GetComponent<Collider>().enabled=false;
            obj.transform.SetParent(padlock,false);
            obj.transform.localPosition=new V(x,y,z);
            obj.transform.localScale=new V(w,h,d);
            obj.GetComponent<Renderer>().sharedMaterial=finish.mat;
        }
        LockPart(steel,0,0,0,.095f,.019f,.019f);
        foreach(int side in new[]{-1,1})LockPart(steel,side*.04f,-.038f,-.012f,.018f,.083f,.039f);
        LockPart(brass,0,-.116f,-.028f,.141f,.103f,.072f);
        LockPart(black,0,-.114f,-.066f,.014f,.031f,.006f);
        Part(steel,0,1.3f,1.02f,.58f,.1f,.15f);
        Part(fault,0,1.24f,1.02f,.41f,.023f,.1f);
        Lamp(HatchCentre+new V(0,1.15f,.83f),C("FFB56B"),.95f,2.35f);
    }
    Transform padlock;
    float hatchAttempt=-10;
    bool FacingHatch(){
        if(hatchBroken||!cam||!padlock||!kit||kit.inspect)return false;
        V offset=cam.transform.position-HatchCentre;
        if(Abs(offset.x)>.87f||offset.z< -2.12f||offset.z>.78f)return false;
        V aim=cam.transform.forward;
        return V.Dot(aim,(padlock.position-cam.transform.position).normalized)>.87f
            || V.Dot(aim,(V.up*.14f-offset).normalized)>.91f;
    }
    bool tryingHatch;
    V hatchEye;
    Quaternion hatchView;
    int hatchClicks;
    float hatchTorch;
    void TryHatch(){
        if(hasHammer&&!signal.ReadyForHatch){hatchNotice=Time.time+4.5f;gear.PlayOneShot(lockTone,.28f);return;}
        if(hasHammer&&player.transform.position.z>HatchCentre.z-1.06f)return;
        if(tryingHatch||lapView>0||deskView>0)return;
        tryingHatch=true;
        hatchAttempt=Time.time;
        hatchClicks=0;
        hatchEye=cam.transform.position;
        hatchView=cam.transform.rotation;
        hatchTorch=torch.intensity;
    }
    void PullHatch(){
        if(!tryingHatch)return;
        float t=Time.time-hatchAttempt;
        float Ease(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
        float kneel=Ease(0,.94f)*(1-Ease(2.19f,3.15f));
        float grip=Ease(.48f,1.14f)*(1-Ease(2.03f,2.5f));
        float tug=Ease(1.14f,1.32f)-Ease(1.32f,1.52f)+Ease(1.58f,1.82f)-Ease(1.82f,2.02f);
        V bar=HatchCentre+new V(0,.215f,-.68f);
        V eye=bar+new V(0,.75f+.042f*tug,(hasHammer?-.58f:-.345f)-.026f*tug);
        cam.transform.position=V.Lerp(hatchEye,eye,kneel);
        cam.transform.rotation=Quaternion.Slerp(hatchView,Quaternion.LookRotation(bar+V.forward*(hasHammer?-.14f:.064f)-eye),kneel);
        cam.nearClipPlane=Lerp(walkingClip,.115f,kneel);
        cam.fieldOfView=Lerp(walkingFov,65,kneel);
        torch.intensity=hatchTorch*(1-.97f*kneel);
        kit.KneelAtHatch(HatchCentre,kneel,grip,tug);
        kit.SetReaderBadgeHidden(t<3.15f);
        int hits=t>=1.82f?2:t>=1.32f?1:0;
        if(hits>hatchClicks){
            gear.PlayOneShot(latch,hits==1?.36f:.5f);
            hatchClicks=hits;
        }
        float age=t-(hits==2?1.82f:1.32f);
        float angle=hits==0||age>.55f?0:16*Sin(age*43)*Exp(-7*age);
        padlock.localRotation=Quaternion.Euler(0,0,angle);
        if(hasHammer)HammerStrike(t,grip);
        if(t>=3.15f)tryingHatch=false;
    }
    bool hatchFound;
    float hatchNotice;
    void UpdateInterior(){
        PullHatch();
        if(!hatchBroken&&signal.Located&&!hatchFound&&activeShell==null&&!kit.inspect){
            V delta=HatchCentre+V.up*.14f-cam.transform.position;
            if(delta.magnitude<2.65f&&cam.transform.position.z<HatchCentre.z+.7f
                &&Abs(delta.x)<.88f&&V.Dot(delta.normalized,cam.transform.forward)>.91f){
                hatchFound=true;
                hatchNotice=Time.time+4;
                gear.PlayOneShot(lockTone,.19f);
            }
        }
        Wander();
        float z=player.transform.position.z;
        float inside=SmoothStep(0,1,InverseLerp(19,24,z));
        outsideSound.volume=Lerp(OutdoorLevel,IndoorLevel,inside);
        if(!Approximately(previousInside,inside)){
            previousInside=inside;
            RenderSettings.fogDensity=Lerp(.016f,.006f,inside);
            float ambient=Lerp(1,.27f,inside);
            RenderSettings.ambientSkyColor=skyOutside*ambient;
            RenderSettings.ambientEquatorColor=horizonOutside*ambient;
            RenderSettings.ambientGroundColor=groundOutside*ambient;
        }
        foreach(var f in failures){
            float t=Time.time+f.offset;
            float drop=SmoothStep(0,1,InverseLerp(.53f,.78f,PerlinNoise(t*.86f,f.offset)));
            float dip=Abs(Repeat(t,8.7f)-4.35f);
            float level=(1-.925f*drop)*Lerp(.12f,1,SmoothStep(0,1,InverseLerp(.08f,.31f,dip)));
            f.lamp.intensity=f.power*level;
            f.tube.SetColor("_EmissionColor",fluorescent*level);
        }
        // Keep the extra cameras off outside security; sample at CCTV cadence.
        bool refresh=powered && z>36 && Time.time>=nextFeed;
        if(refresh)nextFeed=Time.time+.2f;
        foreach(var f in feeds)f.camera.enabled=refresh;
    }
    void ReleaseFeeds(){
        foreach(var f in feeds){
            if(f.camera)f.camera.targetTexture=null;
            f.texture.Release();Destroy(f.texture);
        }
    }
}
