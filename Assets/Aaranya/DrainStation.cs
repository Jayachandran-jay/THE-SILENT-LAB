using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    void DrainStation(){
        var state=Random.state;
        Random.InitState(1702);
        var enamel=Make("Sump motor enamel","306769",.38f,"plastered_wall_02");
        var clay=Make("Nursery terracotta","9A543A",.16f,"plastered_wall_02");
        var loam=Make("Wet potting soil","443222",.09f,"concrete_floor_02");
        var brass=Make("Worn valve brass","AC7942",.43f);
        var leaf=Make("Nursery foliage","597743",.18f);
        var faded=Make("Wilted growth","918142",.14f);
        faded.mat.SetFloat("_Cull",0);leaf.mat.SetFloat("_Cull",0);
        var paddy=Make("Unhulled rice","CEAB65",.1f);
        var millet=Make("Pearl millet","AA895C",.15f);
        // Closed drums for pump casings, flanges, gauges and tapered pots.
        void Drum(Surface m,V a,V b,float r,float top){
            V axis=(b-a).normalized;
            V u=V.Cross(axis,Abs(axis.y)>.9f?V.forward:V.up).normalized;
            V v=V.Cross(axis,u);
            V Dir(int i)=>u*Cos(i*PI/10)+v*Sin(i*PI/10);
            for(int i=0;i<20;i++){
                V f=Dir(i),g=Dir(i+1);
                m.Quad(a+r*f,a+r*g,b+top*g,b+top*f);
                m.Quad(b,b+top*f,b+top*g,b);
                m.Quad(a,a+r*g,a+r*f,a);
            }
        }
        // Duty and backup pumps run through the west cheek of the hatch.
        Block(stone,6.37f,.82f,41.86f,1.48f,.2f,1.98f,true);
        Barrier(new(6.37f,1.19f,41.86f),new(1.43f,.56f,1.95f));
        foreach(float z in new[]{41.38f,42.34f}){
            V P(float x,float y)=>new(x,y,z);
            Block(steel,6.35f,.963f,z,1.26f,.08f,.61f);
            Block(enamel,6.28f,1.06f,z,.84f,.14f,.34f);
            Drum(enamel,P(5.83f,1.25f),P(6.36f,1.25f),.192f,.192f);
            Drum(steel,P(5.75f,1.25f),P(5.83f,1.25f),.158f,.202f);
            for(int j=-4;j<=4;j++)
                Block(black,5.746f,1.25f+j*.029f,z,.012f,.013f,.26f-.009f*j*j);
            for(int j=0;j<16;j++){
                V offset=new V(0,Cos(j*PI/8),Sin(j*PI/8))*.199f;
                Branch(P(5.86f,1.25f)+offset,P(6.33f,1.25f)+offset,.014f,enamel);
            }
            Drum(steel,P(6.35f,1.25f),P(6.54f,1.25f),.1f,.12f);
            Drum(enamel,P(6.49f,1.25f),P(6.74f,1.25f),.256f,.218f);
            Drum(rust,P(6.74f,1.25f),P(7.23f,1.25f),.081f,.081f);
            foreach(float x in new[]{6.78f,7.105f}){
                Drum(steel,P(x,1.25f),P(x+.045f,1.25f),.136f,.136f);
                for(int j=0;j<6;j++){
                    V off=new V(0,Cos(j*PI/3),Sin(j*PI/3))*.109f;
                    Branch(P(x-.015f,1.25f)+off,P(x+.06f,1.25f)+off,.014f,brass);
                }
            }
            Branch(P(6.61f,1.43f),P(6.61f,1.81f),.062f,rust);
            Branch(P(6.61f,1.81f),P(7.22f,1.81f),.063f,rust);
            BodyPart(transform,steel,P(6.61f,1.81f),V.one*.145f);
            Branch(P(6.61f,1.66f),P(6.37f,1.66f),.023f,brass);
            V Wheel(int k)=>new(6.37f,1.66f+.12f*Cos(k*PI/8),z+.12f*Sin(k*PI/8));
            for(int j=0;j<16;j++){
                Branch(Wheel(j),Wheel(j+1),.013f,clay);
                if(j%4==0)Branch(P(6.37f,1.66f),Wheel(j),.01f,clay);
            }
            Branch(P(6.08f,1.42f),P(6.08f,1.6f),.017f,brass);
            V dial=P(6.08f,1.63f);
            Drum(steel,dial,dial-V.forward*.06f,.083f,.083f);
            Drum(paper,dial-V.forward*.06f,dial-V.forward*.065f,.066f,.066f);
            Branch(dial-V.forward*.071f,dial+new V(z>42?.037f:-.04f,.037f,-.071f),.004f,black);
        }
        Sign("DrainPlate",6.36f,.824f,40.802f,.414f,.144f);
        // Slatted bins and loose grain beside the sample return line.
        for(int i=0;i<2;i++){
            float x=6.04f+i*.65f;
            var grain=i==0?paddy:millet;
            Block(wood,x,.88f,40.39f,.595f,.32f,.56f,true);
            for(int j=0;j<3;j++)Block(wood,x,.78f+j*.112f,40.09f,.59f,.1f,.045f);
            Block(grain,x,1.047f,40.39f,.54f,.015f,.52f);
            foreach(int s in new[]{-1,1}){
                Block(wood,x+s*.285f,1.064f,40.39f,.038f,.09f,.56f);
                Block(wood,x,1.064f,40.39f+s*.269f,.59f,.09f,.034f);
            }
            Sign(i==0?"PaddyLot":"MilletLot",x,.89f,40.01f,.384f,.143f);
            for(int j=0;j<410;j++){
                bool spilled=j<100;
                float a=Rand(-.25f,.25f),b=Rand(-.24f,.24f);
                V o=spilled?new(x+a,.728f,39.98f-Abs(b)*2):new(x+a,1.059f+.033f*Max(0,1-14*(a*a+b*b)),40.39f+b);
                float t=Rand(0,PI);
                V d=new V(Cos(t),0,Sin(t))*(i==0?.011f:.005f);
                V w=V.Cross(d,V.up)*(i==0?.32f:.85f);
                var m=j%5==0?paper:grain;
                m.Quad(o-d,o+w,o+V.up*.005f,o-w);
                m.Quad(o+V.up*.005f,o+w,o+d,o-w);
            }
        }
        void Sapling(float x,float z,float h){
            V basePos=new(x,.724f,z);
            Barrier(basePos+V.up*.2f,new(.41f,.4f,.41f));
            Drum(clay,basePos,basePos+V.up*.412f,.151f,.229f);
            Drum(clay,basePos+V.up*.365f,basePos+V.up*.426f,.245f,.245f);
            Drum(loam,basePos+V.up*.426f,basePos+V.up*.432f,.212f,.212f);
            V root=basePos+V.up*.43f;
            V crown=root+new V(-.09f,h,.031f);
            Branch(root,crown,.029f,rust);
            for(int j=0;j<12;j++){
                float angle=j*2.4f;
                V dir=new(Cos(angle),0,Sin(angle));
                V start=V.Lerp(root,crown,.28f+j*.06f);
                V end=start+dir*Rand(.16f,.32f)+V.up*.21f;
                Branch(start,end,.011f,rust);
                for(int k=0;k<18;k++){
                    V p=V.Lerp(start,end,k/18f);
                    V axis=Quaternion.Euler(0,Rand(-77,77),0)*dir*Rand(.11f,.22f);
                    axis.y=Rand(-.14f,.07f);
                    Leaf(p,axis,.037f,k%7==0?faded:leaf);
                }
            }
            for(int j=0;j<23;j++)Leaf(basePos+new V(Rand(-.31f,.28f),.006f,Rand(-.42f,.42f)),
                new(Rand(-.11f,.11f),.004f,.084f),.026f,faded);
        }
        Sapling(5.2f,42.48f,1.42f);
        Sapling(9.48f,39.94f,1.24f);
        Sapling(9.59f,41.15f,.83f);
        // Slotted channel running to the sump.
        Block(black,5.39f,.729f,41.22f,.22f,.009f,1.84f);
        for(int i=0;i<36;i++)Block(steel,5.39f,.737f,40.34f+i*.05f,.224f,.009f,.024f);
        Lamp(new(6.03f,2.88f,41.1f),C("EED5A3"),1.6f,3.25f);
        Random.state=state;
    }
}
