using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public sealed partial class Courtyard
{
    class Rat {
        public Transform root,head;
        public Transform[] tail=new Transform[8],feet=new Transform[4];
        public V[] path;
        public int goal=1,delta=1;
        public float wait,gait,speed;
    }
    readonly List<Rat> colony=new();
    Surface fur,ears,pulse;
    Transform BodyPart(Transform parent,Surface mat,V local,V scale){
        var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var col=o.GetComponent<Collider>();col.enabled=false;Destroy(col);
        o.transform.SetParent(parent,false);o.transform.localPosition=local;
        o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=mat.mat;
        return o.transform;
    }
    void RatRoute(params V[] path){
        var r=new Rat{root=new GameObject("Roof rat").transform,path=path,wait=Rand(0,2)};
        colony.Add(r);
        r.root.SetParent(transform,false);
        r.root.position=path[0]+V.up*.725f;
        r.root.rotation=Q.LookRotation(path[1]-path[0]);
        BodyPart(r.root,fur,new(0,.06f,-.024f),new(.108f,.105f,.192f));
        BodyPart(r.root,fur,new(0,.06f,.048f),new(.083f,.087f,.136f));
        r.head=new GameObject("Snout").transform;r.head.SetParent(r.root,false);
        r.head.localPosition=new(0,.059f,.098f);
        BodyPart(r.head,fur,V.zero,new(.075f,.071f,.087f));
        BodyPart(r.head,fur,new(0,-.012f,.038f),new(.049f,.042f,.053f));
        BodyPart(r.head,ears,new(0,-.016f,.064f),V.one*.013f);
        for(int side=-1;side<=1;side+=2){
            BodyPart(r.head,ears,new(side*.029f,.027f,-.011f),new(.029f,.034f,.012f));
            BodyPart(r.head,darkGlass,new(side*.029f,.005f,.022f),V.one*.014f);
        }
        for(int i=0;i<4;i++)r.feet[i]=BodyPart(r.root,ears,new(i%2==0?-.034f:.034f,.011f,i<2?-.052f:.061f),new(.019f,.021f,.051f));
        for(int i=0;i<8;i++)r.tail[i]=BodyPart(r.root,ears,V.zero,new(.014f-i*.0013f,.014f-i*.0013f,.039f));
    }
    void AgeOffices(){
        fur=Make("Agouti fur","40332C",.09f,"plastered_wall_02");
        ears=Make("Rat ears","79534B");
        pulse=Glow("Recorder activity","71D4A2",1);
        Block(pulse,-.74f,1.69f,42.467f,.042f,.012f,.014f);
        Lamp(new(-1.06f,1.91f,42.03f),C("5AC8AA"),.72f,1.8f);
        // Keep paths between the actual door jambs and away from chair legs.
        RatRoute(new(-3.6f,0,26.72f),new(.1f,0,26.72f),new(1.59f,0,27.2f),new(1.57f,0,32.3f));
        RatRoute(new(6.3f,0,33.3f),new(1.5f,0,33.3f),new(-1.56f,0,33.4f),new(-4.6f,0,33.4f));
        RatRoute(new(-7,0,39.3f),new(-1.2f,0,39.55f),new(3.9f,0,39.42f),new(4.1f,0,42.65f));
        RatRoute(new(8.7f,0,25.6f),new(3.1f,0,25.6f),new(2.54f,0,27.2f),new(2.58f,0,30.52f));
        var layer=new Surface{mat=DustMaterial(residue,"Interior powder and grime")};
        surfaces.Add(layer);
        void Patch(V center,V a,V b){
            int n=layer.uv.Count;
            layer.Quad(center-a-b,center-a+b,center+a+b,center+a-b);
            layer.uv[n]=Vector2.zero;layer.uv[n+1]=Vector2.up;
            layer.uv[n+2]=Vector2.one;layer.uv[n+3]=Vector2.right;
        }
        for(int side=-1;side<=1;side+=2){
            for(int i=0;i<5;i++){
                Patch(new(side*9.911f,2.14f,26.55f+4*i),V.forward*(-side*2),V.up*1.39f);
                Patch(new(side*9.19f,.724f,26.55f+4*i),V.right*.72f,V.forward*2);
            }
            foreach(float z in new[]{31.1f,37.8f})
                Patch(new(side*5.98f,2.14f,z-.108f),V.right*3.84f,V.up*1.39f);
            foreach(float z in new[]{29.14f,35.74f}){
                Patch(new(side*4.46f,1.509f,z),V.right*1.001f,V.forward*.425f);
                Patch(new(side*7.72f,1.509f,z+.22f),V.right*1.001f,V.forward*.425f);
            }
            foreach(float z in new[]{29.47f,36.15f})
                Patch(new(side*1.908f,2.63f,z),-side*V.forward*1.49f,V.up*.83f);
        }
    }
    void Wander(){
        float t=Time.time,dt=Min(Time.deltaTime,.05f);
        float level=Repeat(t,2.9f)<.21f?.14f:1.6f;
        if(pulse!=null && pulse.mat) pulse.mat.SetColor("_EmissionColor",fluorescent*level);
        foreach(var r in colony){
            float distance=(player.transform.position-r.root.position).sqrMagnitude;
            bool visible=distance<196 && player.transform.position.z>20;
            if(r.root.gameObject.activeSelf!=visible)r.root.gameObject.SetActive(visible);
            if(!visible)continue;
            V target=r.path[r.goal]+V.up*.725f;
            V direction=target-r.root.position;
            bool flee=distance<5;
            if(direction.sqrMagnitude<.008f){
                if(r.goal==0||r.goal==r.path.Length-1)r.delta*=-1;
                r.goal+=r.delta;r.wait=Rand(.25f,2.6f);
                direction=r.path[r.goal]+V.up*.725f-r.root.position;
            }
            r.wait-=dt;
            float pace=flee?2.8f:r.wait>0?0:1.14f;
            if(pace>0)r.root.rotation=Q.RotateTowards(r.root.rotation,Q.LookRotation(direction),dt*610);
            float forward=Max(0,V.Dot(r.root.forward,direction.normalized));
            r.speed=MoveTowards(r.speed,pace*forward,dt*10);
            r.root.position=V.MoveTowards(r.root.position,r.root.position+direction,r.speed*dt);
            r.gait+=r.speed*dt*26;
            r.head.localRotation=Q.Euler(9+5*Sin(t*11),Sin(t*5)*(r.speed<.1f?23:4),0);
            for(int i=0;i<4;i++){
                float a=r.gait+(i==1||i==2?PI:0);
                float m=Min(1,r.speed);
                r.feet[i].localPosition=new(i%2==0?-.034f:.034f,.011f+.017f*m*Max(0,Sin(a)),(i<2?-.052f:.061f)+.025f*m*Cos(a));
            }
            V p=new(0,.048f,-.092f);
            for(int i=0;i<8;i++){
                V next=new(.052f*Sin(i*.47f+t*3)*i/8,Max(.011f,p.y-.013f),p.z-.028f);
                r.tail[i].localPosition=(p+next)*.5f;
                r.tail[i].localRotation=Q.LookRotation(next-p);p=next;
            }
        }
    }
}
