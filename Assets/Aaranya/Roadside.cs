using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public sealed partial class Courtyard
{
    // The gate faces south. The through road runs east-west, centred at z = -10.
    void Roadside()
    {
        var reflector=Make("Road reflector","DA412A",.62f);
        var soil=Make("Red loam","935B40",.19f,"concrete_floor_02");
        var road=Make("Weathered tar","48464A",.27f,"concrete_floor_02");
        var gravel=Make("Exposed aggregate","665549",.14f,"concrete_floor_02");
        var paint=Make("Old limewash","D9D2AF",.12f,"plastered_wall_02");
        var field=Make("Farmland","666734",.12f,"concrete_floor_02");
        SlabAroundHatch(field,-.39f,0,210,.54f,192);
        Block(soil,0,-.154f,-10,164,.22f,16,true);
        Block(road,0,-.08f,-4.2f,7.6f,.16f,4.4f,true);
        Block(road,0,-.09f,-10,164,.18f,7.2f,true);
        Barrier(new(0,1,-24),new(80,4,.2f));
        for(int side=-1;side<=1;side+=2){
            Barrier(new(side*37,1,-12),new(.2f,4,26));
            Barrier(new(side*27,1,-2),new(21,4,.2f));
            for(int i=-65;i<65;i++){
                float x=i+.5f;
                float edge=-10+side*3.6f;
                if(side==1 && Abs(x)<4)continue;
                Block(gravel,x,-.028f,edge,1,.063f,Rand(.12f,.53f));
                if(Rand(0,1)>.15f)Block(paint,x,.005f,edge-side*.34f,Rand(.76f,1),.004f,.076f);
                for(int j=0;j<8;j++){
                    float d=Rand(.03f,.13f);
                    Block(gravel,x+Rand(-.5f,.5f),-.025f,edge+side*Rand(.2f,1.4f),d,d*.55f,d*.69f);
                }
                for(int j=0;j<12;j++){
                    V p=new(x+Rand(-.5f,.5f),-.06f,edge+side*Rand(1.35f,3.65f));
                    RegisterGrass(p);
                    for(int k=0;k<5;k++)
                        Leaf(p,new(Rand(-.18f,.18f),Rand(.15f,.62f),Rand(-.18f,.18f)),.024f,foliage[k%4]);
                }
            }
            for(int i=-54;i<55;i+=6){
                if(side>0 && Abs(i)<6)continue;
                float z=-10+side*4.72f;
                Block(paint,i,.28f,z,.16f,.66f,.16f,true);
                Block(steel,i,.43f,z,.17f,.19f,.17f);
                Block(reflector,i,.46f,z,.175f,.037f,.095f);
            }
        }
        for(int x=-66;x<67;x+=5)
            Block(paint,x,.005f,-10,Rand(1.1f,2.35f),.005f,.094f);
        for(int i=0;i<75;i++)
            Breakup(new(Rand(-42,42),.011f,-10+(i%2==0?1:-1)*Rand(.85f,3.48f)),Rand(.21f,.81f),gravel);
        Breakup(new(1.35f,.011f,-4.7f),.65f,gravel);
        Breakup(new(-1.5f,.011f,-7.7f),.78f,gravel);
        for(int j=0;j<3;j++)
            for(int i=-7;i<=7;i++)
                Palm(new(i*7+Rand(-2,2),-.13f,-20-j*10+Rand(-2,2)),Rand(6,12));
        for(int i=-8;i<=8;i++){
            float x=i*7+Rand(-1,1);
            float z=Abs(x)>19?-3:-22;
            Block(rust,x,2.4f,z,.54f,5,.54f,true);
            for(int j=0;j<6;j++){
                V tip=new(x+Rand(-2.9f,2.9f),Rand(4.8f,7.8f),z+Rand(-2,2));
                Branch(new(x,2.9f,z),tip,.105f,rust);
                Bush(tip,2.45f,360);
            }
        }
        for(int i=0;i<135;i++)Bush(new(Rand(-55,55),.35f,Rand(-23,-18)),Rand(.8f,1.95f),135);
        for(int i=-4;i<=4;i++)Pole(i*16+6,paint);
        // Bilingual sign faces the gate (+Z).
        foreach(float x in new[]{-5.45f,-2.55f})Block(steel,x,1.31f,-15.85f,.095f,2.72f,.095f,true);
        Block(paint,-4,2.22f,-15.8f,3.95f,1.65f,.085f,true);
        var sign=Make("Kongu road directions","FFFFFF",.14f,"KonguDirections");
        sign.Quad(new(-2.08f,1.44f,-15.74f),new(-2.08f,3,-15.74f),
                  new(-5.92f,3,-15.74f),new(-5.92f,1.44f,-15.74f));
        sign.uv=new(){Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        // Distant foothills beyond the coconut grove.
        for(int i=-90;i<90;i+=2){
            float Height(float x)=>6+18*PerlinNoise(4+x*.026f,7)+3*PerlinNoise(x*.12f,9);
            field.Quad(new(i,-1,-64),new(i+2,-1,-64),new(i+2,Height(i+2),-64),new(i,Height(i),-64));
        }
    }

    void Breakup(V p,float radius,Surface aggregate)
    {
        V Rim(int i){
            float a=i*PI/12;
            return new V(Cos(a),0,.68f*Sin(a))*radius*(.63f+.78f*PerlinNoise(p.x+Cos(a)*4,Sin(a)*4));
        }
        for(int i=0;i<24;i++){
            V a=Rim(i),b=Rim(i+1);
            aggregate.Quad(p+a,p+a*.74f,p+b*.74f,p+b);
            water.Quad(p,p+b*.74f,p+a*.74f,p);
            if(i%4!=0)continue;
            V start=p+a;
            for(int k=0;k<7;k++){
                V end=start+a*.26f+new V(Rand(-.12f,.12f),0,Rand(-.12f,.12f));
                V width=V.Cross(V.up,end-start).normalized*(.021f-.0026f*k);
                black.Quad(start+width,start-width,end-width,end+width);
                start=end;
            }
        }
    }

    void Branch(V a,V b,float radius,Surface surface){
        V axis=(b-a).normalized;
        V u=V.Cross(axis,Abs(axis.y)>.9f?V.forward:V.up).normalized*radius;
        V v=V.Cross(axis,u);
        int sides=radius>.07f?8:4;
        V Offset(float angle)=>u*Cos(angle)+v*Sin(angle);
        for(int k=0;k<sides;k++){
            V c=Offset(2*PI*k/sides),d=Offset(2*PI*(k+1)/sides);
            surface.Quad(a+c,a+d,b+d,b+c);
        }
    }

    void Palm(V p,float height){
        V bend=new(Rand(-1.4f,1.4f),0,Rand(-1,1));
        V Trunk(float t)=>p+V.up*(height*t)+bend*t*t;
        Barrier(p+V.up,new(.4f,2.2f,.4f));
        for(int j=0;j<27;j++)
            Branch(Trunk(j/27f),Trunk((j+1)/27f),.212f-.003f*j,j%4==0?stone:rust);
        V crown=Trunk(1);
        for(int j=0;j<15;j++){
            float a=j*2.4f;
            V dir=new(Cos(a),0,Sin(a)),across=V.Cross(dir,V.up);
            float reach=Rand(2.35f,3.95f),drop=Rand(1.3f,4.8f);
            V Rib(float t)=>crown+dir*(reach*t)+V.up*(t*(3-drop*t));
            var leaf=foliage[j%3];
            for(int k=0;k<22;k++){
                float t=k/22f;
                V start=Rib(t);
                Branch(start,Rib(t+1/22f),.035f*(1-t),leaf);
                float span=.13f+.54f*Sin(PI*t);
                for(int side=-1;side<=1;side+=2)
                    Leaf(start,across*(span*side)+dir*.33f-V.up*span*Rand(.54f,1.1f),.119f,leaf);
            }
        }
    }

    void Pole(float x,Surface paint){
        Block(stone,x,3.8f,-16.7f,.21f,7.75f,.23f,true);
        Block(paint,x,.64f,-16.7f,.225f,1.35f,.245f);
        Block(steel,x,7.31f,-16.7f,.11f,.1f,2.1f);
        for(int j=-1;j<=1;j++){
            float z=-16.7f+j*.84f;
            Block(black,x,7.45f,z,.11f,.23f,.11f);
            V Wire(float t)=>new(x+t*16,7.55f-2.6f*t*(1-t),z);
            for(int k=0;k<16;k++)Branch(Wire(k/16f),Wire((k+1)/16f),.016f,black);
        }
    }
}
