using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    void FieldDetails(){
        var inox=Make("Brushed stainless","A9ABA6",.65f);
        inox.mat.SetFloat("_Metallic",.72f);
        var coffee=Make("Filter coffee","422116",.62f);
        var soil=Make("Nursery loam","432F21",.15f,"concrete_floor_02");
        var straw=Make("Dried rice","AD893E",.1f);
        var rice=Make("Rice shoots","71833A",.12f);
        straw.mat.SetFloat("_Cull",0);rice.mat.SetFloat("_Cull",0);
        // A small comparison tray in the first right-hand office.
        const float x=6.08f,z=27.66f;
        Block(steel,x,1.12f,z,1.55f,.8f,.64f,true);
        Block(wood,x,1.54f,z,1.62f,.05f,.69f);
        Sign("TrialRice",x,1.31f,z-.386f,.89f,.202f);
        for(int side=-1;side<=1;side+=2){
            float cx=x+side*.38f;
            Block(trim,cx,1.615f,z,.718f,.1f,.52f);
            Block(soil,cx,1.67f,z,.678f,.023f,.48f);
            for(int i=0;i<8;i++)for(int j=0;j<5;j++){
                V root=new(cx+(i-3.5f)*.078f,1.682f,z+(j-2)*.085f);
                bool wilt=side<0||i<2;
                for(int k=0;k<5;k++){
                    float a=k*2.4f+i;
                    V tip=new V(Cos(a)*.069f,wilt?Rand(.035f,.092f):Rand(.11f,.195f),Sin(a)*.069f);
                    Leaf(root,tip,.006f,wilt?straw:rice);
                }
            }
            Branch(new(cx,1.55f,z+.29f),new(cx,1.88f,z+.29f),.016f,steel);
        }
        // Split the header above the dying tray and leave the snapped end hanging.
        Branch(new(x-.77f,1.88f,z+.29f),new(x-.31f,1.88f,z+.29f),.023f,rust);
        Branch(new(x-.31f,1.88f,z+.29f),new(x-.22f,1.748f,z+.1f),.021f,rust);
        Branch(new(x-.15f,1.88f,z+.29f),new(x+.765f,1.88f,z+.29f),.023f,steel);
        for(int i=0;i<6;i++)Branch(new(x+i*.12f,1.88f,z+.29f),new(x+i*.12f,1.84f,z+.12f),.008f,black);
        var report=Make("Pollachi samples","FFFFFF",.15f,"SoilFile");
        var badgeK=Make("Staff 027","FFFFFF",.33f,"StaffK");
        var badgeR=Make("Staff 014","FFFFFF",.33f,"StaffR");
        void PrintOnDesk(Surface m,V p,float w,float h,float angle){
            var q=Quaternion.Euler(0,angle,0);
            V a=q*V.right*w*.5f,b=q*V.forward*h*.5f;
            int k=m.pos.Count;
            m.Quad(p-a-b,p-a+b,p+a+b,p+a-b);
            m.uv[k]=Vector2.zero;m.uv[k+1]=Vector2.up;m.uv[k+2]=Vector2.one;m.uv[k+3]=Vector2.right;
        }
        void Round(Surface m,V p,float r,float top,float h){
            V At(int k,float radius,float y)=>p+new V(radius*Cos(k*PI/12),y,radius*Sin(k*PI/12));
            for(int i=0;i<24;i++){
                m.Quad(At(i,r,0),At(i,top,h),At(i+1,top,h),At(i+1,r,0));
                m.Quad(p+V.up*h,At(i+1,top,h),At(i,top,h),p+V.up*h);
            }
        }
        foreach(int s in new[]{-1,1}){
            float desk=4.46f*s;
            V p=new(desk+.682f,1.513f,29.23f);
            Round(inox,p,.071f,.085f,.032f);
            Round(coffee,p+V.up*.032f,.066f,.066f,.002f);
            Round(inox,p+V.up*.033f,.032f,.046f,.11f);
            Round(coffee,p+V.up*.143f,.041f,.041f,.0015f);
            V id=new(desk+.68f,1.514f,28.903f);
            PrintOnDesk(s==1?badgeK:badgeR,id,.105f,.13f,s*12);
            V clip=id+V.forward*.067f+V.right*(s*.014f);
            for(int i=0;i<2;i++){
                V loop=clip+new V(.155f,.001f,.087f*i);
                Branch(clip,loop,.006f,trim);
                Branch(loop,clip+new V(.201f,0,.048f),.006f,trim);
            }
            PrintOnDesk(report,new(desk-.72f,1.58f,29.22f),.255f,.306f,6*s);
            V tin=new(desk+.73f,1.51f,35.75f);
            for(int i=0;i<3;i++)Round(inox,tin+V.up*(.073f*i),.079f,.088f,.071f);
            Round(inox,tin+V.up*.219f,.091f,.086f,.016f);
            foreach(int j in new[]{-1,1})
                Branch(tin+V.right*j*.088f,tin+new V(j*.088f,.287f,0),.008f,steel);
            Branch(tin+new V(-.09f,.287f,0),tin+new V(.09f,.287f,0),.011f,black);
        }
    }

    const int TrackCount=40;
    readonly Renderer[] tracks=new Renderer[TrackCount];
    readonly float[] printed=new float[TrackCount];
    readonly Color[] stains=new Color[TrackCount];
    MaterialPropertyBlock treadProps;
    Material treadInk;
    Mesh sole;
    float waterLoad,mudLoad;
    int nextTrack;
    void PrepareTracks(){
        treadInk=DustMaterial(Texture2D.whiteTexture,"Boot tread");
        treadProps=new MaterialPropertyBlock();
        var shape=new Surface();
        for(int row=0;row<10;row++){
            if(row==3)continue;
            float z=(row-4.5f)*.028f;
            float w=row==9?.036f:row==0||row==4?.044f:.055f;
            foreach(int side in new[]{-1,1}){
                V a=new(side*.004f,0,z+.004f),b=new(side*w,0,z-.008f);
                V depth=V.forward*.018f;
                if(side==1)shape.Quad(a,a+depth,b+depth,b);
                else shape.Quad(b,b+depth,a+depth,a);
            }
        }
        sole=new Mesh{name="Boot sole"};
        sole.SetVertices(shape.pos);sole.SetUVs(0,shape.uv);sole.SetTriangles(shape.indices,0);
        for(int i=0;i<TrackCount;i++){
            var go=new GameObject("Footprint "+i);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=sole;
            var r=tracks[i]=go.AddComponent<MeshRenderer>();
            r.sharedMaterial=treadInk;r.enabled=false;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    void TrackStep(V pos,float side,bool grass,bool porch){
        if(!porch){
            waterLoad=Max(waterLoad,wetness);
            if(grass||(pos.z< -2&&Abs(pos.z+10)>3.7f))mudLoad=Max(mudLoad,wetness);
        }
        float strength=Max(mudLoad,waterLoad);
        if(strength<.055f)return;
        Color ink=Color.Lerp(C("101A21"),C("583320"),Clamp01(mudLoad*2));
        ink.a=strength*.79f;
        waterLoad*=.79f;mudLoad*=.86f;
        V p=pos+player.transform.right*(side*.116f);
        if(Abs(p.x-HatchCentre.x)<.85f&&Abs(p.z-HatchCentre.z)<1.1f)return;
        if(!Physics.Raycast(p+V.up*.19f,V.down,out var hit,.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            ||hit.collider.gameObject!=gameObject||hit.normal.y<.98f)return;
        p.y=hit.point.y+.007f;
        if(grass&&Abs(p.x)>6&&pos.z>=-2)p.y=Max(p.y,.027f);
        int i=nextTrack++%TrackCount;
        tracks[i].transform.SetPositionAndRotation(p,player.transform.rotation*Quaternion.Euler(0,side*6,0));
        printed[i]=Time.time;stains[i]=ink;tracks[i].enabled=true;
    }
    void FadeTracks(){
        for(int i=0;i<TrackCount;i++){
            var r=tracks[i];
            if(!r.enabled)continue;
            float age=Time.time-printed[i];
            if(age>=24){r.enabled=false;continue;}
            Color c=stains[i];c.a*=1-SmoothStep(0,1,InverseLerp(4,24,age));
            treadProps.SetColor("_BaseColor",c);r.SetPropertyBlock(treadProps);
        }
    }
}
