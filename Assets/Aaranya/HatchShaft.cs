using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // Cut the rendered slabs at the shaft, retaining solid collision for this chapter.
    void SlabAroundHatch(Surface material,float y,float z,float width,float height,float depth){
        float left=HatchCentre.x-.71f,right=HatchCentre.x+.71f;
        float front=HatchCentre.z-.95f,back=HatchCentre.z+.95f;
        void Section(float x0,float x1,float z0,float z1){
            Block(material,(x0+x1)/2,y,(z0+z1)/2,x1-x0,height,z1-z0);
        }
        Section(-width/2,width/2,z-depth/2,front);
        Section(-width/2,width/2,back,z+depth/2);
        Section(-width/2,left,front,back);
        Section(right,width/2,front,back);
        Barrier(new(0,y,z),new(width,height,depth));
    }
    void ShaftPreview(){
        V P(float x,float y,float z)=>HatchCentre+new V(x,y,z);
        void Box(Surface m,float x,float y,float z,float w,float h,float d)
            =>Block(m,HatchCentre.x+x,HatchCentre.y+y,HatchCentre.z+z,w,h,d);
        var concrete=Make("H-02 damp concrete","505550",.28f,"plastered_wall_02");
        var rail=Make("H-02 worn ladder","BB8533",.39f,"concrete_floor_02");
        foreach(int s in new[]{-1,1}){
            Box(concrete,s*.746f,-1.97f,0,.09f,4,1.9f);
            Box(concrete,0,-1.97f,s*.988f,1.41f,4,.09f);
            Box(rail,s*.272f,-1.95f,.698f,.047f,3.91f,.062f);
            for(int i=0;i<5;i++){
                float y=-.29f-i*.82f;
                Box(steel,s*.272f,y,.816f,.037f,.045f,.24f);
                Box(steel,s*.69f,y,0,.024f,.048f,1.88f);
                Box(steel,0,y,s*.934f,1.39f,.048f,.024f);
            }
        }
        for(int i=0;i<13;i++){
            float y=-.128f-i*.294f;
            Branch(P(-.28f,y,.672f),P(.28f,y,.672f),.021f,rail);
        }
        for(int i=0;i<3;i++){
            float z=.37f-i*.232f;
            Branch(P(-.579f,-3.9f,z),P(-.579f,-.064f,z),.07f,i==1?steel:rust);
            for(int j=0;j<4;j++){
                float y=-.25f-j*.91f;
                Branch(P(-.579f,y,z),P(-.579f,y-.069f,z),.084f,steel);
            }
        }
        Box(black,0,-3.96f,0,1.42f,.06f,1.9f);
        Box(steel,.645f,-.51f,.18f,.1f,.52f,.24f);
        Box(fault,.585f,-.51f,.18f,.028f,.4f,.15f);
        for(int i=-2;i<=2;i++)Box(black,.56f,-.51f+i*.084f,.18f,.023f,.014f,.178f);
        Lamp(P(.35f,-.48f,.2f),C("FFA15C"),.84f,1.74f);
        Lamp(P(-.11f,-1.72f,.46f),C("79C2CF"),.52f,1.7f);
        void Tape(string name,float z,float slope){
            var strip=Make(name,"FFFFFF",.26f,name);
            strip.mat.SetFloat("_Cull",0);
            V Point(float u,float v)=>P((u-.5f)*1.46f,.031f-.054f*Sin(u*PI),z+(u-.5f)*slope+(v-.5f)*.154f);
            for(int i=0;i<16;i++){
                float a=i/16f,b=(i+1)/16f;
                int k=strip.pos.Count;
                strip.Quad(Point(a,0),Point(a,1),Point(b,1),Point(b,0));
                strip.uv[k]=new(a,0);strip.uv[k+1]=new(a,1);
                strip.uv[k+2]=new(b,1);strip.uv[k+3]=new(b,0);
            }
        }
        Tape("RestrictedTape",.24f,.21f);
        Tape("ReleaseTape",-.25f,-.12f);
    }
}
