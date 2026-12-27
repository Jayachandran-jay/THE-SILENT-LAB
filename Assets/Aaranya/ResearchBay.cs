using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    Transform hammer,hatchLid;
    bool hasHammer,hatchBroken;
    float pickupTime=-10;
    Transform FixturePiece(Transform parent,Surface mat,V pos,V size,PrimitiveType type=PrimitiveType.Cube){
        var p=GameObject.CreatePrimitive(type);
        p.GetComponent<Collider>().enabled=false;
        p.transform.SetParent(parent,false);
        p.transform.localPosition=pos;
        p.transform.localScale=size;
        p.GetComponent<Renderer>().sharedMaterial=mat.mat;
        return p.transform;
    }
    bool CanCollect(){
        if(!hammer||hasHammer||kit.inspect)return false;
        V d=hammer.position-cam.transform.position;
        return d.magnitude<2.2f&&V.Dot(d.normalized,cam.transform.forward)>.77f;
    }
    void ResearchBay(){
        var leaf=Make("Wilted samples","74703D",.14f,"plastered_wall_02");
        leaf.mat.SetFloat("_Cull",0);
        var clay=Make("Soil specimens","62412A",.08f,"concrete_floor_02");
        var glassware=Make("Clouded laboratory glass","8DAEAA",.78f);
        var sap=Make("Plant extract","63792C",.6f);
        var benchDust=new Surface{mat=DustMaterial(residue,"Sample bench dust")};
        surfaces.Add(benchDust);
        foreach(int s in new[]{-1,1}){
            float x=s*3.22f;
            Block(trim,x,1.135f,22,.91f,.82f,3.26f,true);
            Block(wood,x,1.58f,22,1.04f,.075f,3.39f,true);
            for(int i=0;i<4;i++){
                Block(steel,s*2.755f,1.13f,20.8f+i*.8f,.033f,.72f,.765f);
                Block(rust,s*2.726f,1.39f,20.8f+i*.8f,.038f,.042f,.29f);
            }
            int first=benchDust.pos.Count;
            benchDust.Quad(new(x-.52f,1.62f,20.31f),new(x-.52f,1.62f,23.69f),new(x+.52f,1.62f,23.69f),new(x+.52f,1.62f,20.31f));
            for(int i=0;i<4;i++)benchDust.uv[first+i]=new Vector2(i>1?1:0,i==1||i==2?1:0);
            for(int j=0;j<4;j++){
                V pot=new(x+s*(j%2-.5f)*.35f,1.62f,22.65f+j/2*.44f);
                Branch(pot,pot+V.up*.21f,.146f,rust);
                Branch(pot+V.up*.18f,pot+V.up*.218f,.159f,clay);
                BodyPart(transform,clay,pot+V.up*.21f,new(.29f,.047f,.29f));
                V stem=pot+V.up*.22f;
                V end=stem+new V(Rand(-.1f,.1f),Rand(.19f,.45f),.06f);
                Branch(stem,end,.008f,leaf);
                for(int k=0;k<9;k++)Leaf(V.Lerp(stem,end,k/9f),new V(.14f*Sin(k*2.4f),Rand(-.1f,.066f),.15f*Cos(k*2.4f)),.044f,leaf);
            }
            for(int row=0;row<2;row++){
                float z=20.82f+row*.53f;
                for(int i=-1;i<=1;i+=2)Block(steel,x+i*.28f,1.709f,z,.022f,.175f,.197f);
                foreach(float y in new[]{1.634f,1.766f})Block(wood,x,y,z,.58f,.021f,.195f);
                for(int i=-3;i<=3;i++){
                    V p=new(x+i*.076f,1.646f,z);
                    if(s<0&&i>0)continue;
                    Branch(p,p+V.up*.143f,.027f,i%2==0?sap:clay);
                    Branch(p+V.up*.143f,p+V.up*.224f,.027f,glassware);
                    Branch(p+V.up*.224f,p+V.up*.247f,.032f,i%3==0?rust:trim);
                    Branch(p+V.up*.153f,p+V.up*.18f,.028f,paper);
                }
            }
            for(int i=0;i<44;i++){
                V p=new(x+Rand(-.4f,.4f),1.623f,Rand(22.24f,23.58f));
                Block(clay,p.x,p.y,p.z,.023f,.009f,.019f);
            }
        }
        // Broken vials and spilled potting soil stay clear of the central aisle.
        for(int j=0;j<6;j++){
            V p=new(-Rand(1.94f,2.6f),.749f,Rand(20.55f,22.65f));
            Branch(p,p+new V(.08f,.002f,.055f),.024f,glassware);
            for(int i=0;i<13;i++){
                V v=p+new V(Rand(-.19f,.19f),-.026f,Rand(-.19f,.19f));
                V a=new(Rand(.009f,.04f),0,.006f);
                (i%3==0?glassware:clay).Quad(v,v+V.forward*.027f,v+a+V.up*.009f,v+a);
            }
        }
        Sign("CropLab",3.22f,1.323f,20.274f,.81f,.1944f);
        Sign("CropLab",-3.22f,1.323f,20.274f,.81f,.1944f);
        hammer=new GameObject("Maintenance hammer").transform;
        hammer.SetParent(transform,false);
        hammer.position=new(2.97f,1.666f,21.94f);
        hammer.rotation=Q.Euler(0,62,90);
        FixturePiece(hammer,wood,new(0,0,.075f),new(.039f,.04f,.39f));
        FixturePiece(hammer,black,new(0,0,-.03f),new(.045f,.046f,.17f));
        FixturePiece(hammer,rust,new(0,0,.178f),new(.049f,.05f,.036f));
        FixturePiece(hammer,steel,new(0,0,.244f),new(.075f,.193f,.079f));
        foreach(int s in new[]{-1,1})FixturePiece(hammer,stone,new(0,s*.105f,.244f),new(.08f,.024f,.08f));
    }
    void HammerStrike(float t,float grip){
        float strike=SmoothStep(0,1,InverseLerp(1.06f,1.32f,t))-SmoothStep(0,1,InverseLerp(1.32f,1.6f,t))
            +SmoothStep(0,1,InverseLerp(1.6f,1.82f,t))-SmoothStep(0,1,InverseLerp(1.82f,2.12f,t));
        hammer.gameObject.SetActive(grip>.015f);
        Q swing=Q.Euler(0,-29,0)*Q.Euler(Lerp(-57,20,strike),0,0);
        V impact=HatchCentre+new V(0,.293f,-.936f);
        V wrist=impact-Q.Euler(0,-29,0)*Q.Euler(20,0,0)*new V(0,-.117f,.244f);
        wrist+=V.up*(.089f*(1-strike))+V.right*.22f*(1-grip);
        hammer.SetPositionAndRotation(wrist,swing);
        kit.SwingHammer(wrist,swing,grip);
        if(t<1.82f)return;
        if(!hatchBroken){
            hatchBroken=true;
            signal.HatchOpen=true;
            Barrier(HatchCentre+new V(0,.87f,.83f),new V(1.37f,1.7f,.23f));
            if(tryingHatch)gear.PlayOneShot(hinge,.64f);
        }
        float f=Clamp01((t-1.82f)*2.3f);
        padlock.position=HatchCentre+new V(.49f*f,.292f+.15f*Sin(f*PI)-.12f*f,-.936f-.29f*f);
        padlock.rotation=Q.Euler(90*f,130*f,0);
        hatchLid.localRotation=Q.Euler(82*SmoothStep(0,1,InverseLerp(2.08f,3.1f,t)),0,0);
    }
}

public sealed partial class FieldKit
{
    public void SwingHammer(V grip,Q swing,float weight){
        if(!deck||weight<=0)return;
        var hand=bones["hand_r"];
        V middle=bones["middle_01_r"].position-hand.position;
        V across=bones["index_01_r"].position-bones["pinky_01_r"].position;
        Q turn=swing*Q.LookRotation(V.left,V.up)*Q.Inverse(Q.LookRotation(middle,V.Cross(middle,across)));
        Q pose=Q.Slerp(hand.rotation,turn*hand.rotation,weight);
        Reach(bones["upperarm_r"],bones["lowerarm_r"],hand,V.Lerp(hand.position,grip-turn*middle*.72f+swing*V.up*.027f,weight),V.right-V.up);
        hand.rotation=pose;
        foreach(string finger in fingers){
            var a=bones[finger+"_01_r"];var b=bones[finger+"_02_r"];var c=bones[finger+"_03_r"];
            V end=grip+V.Project(a.position-grip,swing*V.forward)-swing*V.up*.026f;
            Reach(a,b,c,V.Lerp(c.position,end,weight),swing*V.left);
            c.rotation=Q.Slerp(c.rotation,Q.FromToRotation(c.position-b.position,swing*V.right)*c.rotation,weight);
        }
    }
}
