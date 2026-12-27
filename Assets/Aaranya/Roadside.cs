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

    // Keep crop generation independent of the random layout in the compound.
    void FarmBelt(){
        var saved=UnityEngine.Random.state;
        UnityEngine.Random.InitState(731);
        var bund=Make("Packed field banks","A47448",.13f,"concrete_floor_02");
        var meadow=Make("Pasture","859546",.1f,"plastered_wall_02");
        var ditch=Make("Irrigation water","526F67",.91f);
        var rice=new[]{Make("Paddy shoots","759637"),Make("Rice canopy","9BAD43"),
            Make("Ripening rice","C2AE53"),Make("Wild grass","607D35")};
        foreach(var s in rice)s.mat.SetFloat("_Cull",0);

        void Plot(float x,float z,float width,float depth,int variety,bool near){
            // A narrow watercourse runs between the raised earthen bunds.
            Block(ditch,x,-.094f,z,width-.06f,.08f,depth-.06f);
            Block(variety==3?meadow:bund,x,-.063f,z,width-1.35f,.1f,depth-1.35f);
            foreach(int side in new[]{-1,1}){
                Block(bund,x+side*(width*.5f-.78f),.035f,z,.32f,.2f,depth-1.24f);
                Block(bund,x,.034f,z+side*(depth*.5f-.78f),width-1.85f,.2f,.32f);
            }
            bool across=variety==1;
            V along=across?V.right:V.forward, cross=across?V.forward:V.right;
            float span=(across?depth:width)-2,length=(across?width:depth)-2;
            int count=CeilToInt(span/(near?.48f:.74f));
            float spacing=span/count;
            int segments=CeilToInt(length/(near?.72f:1.6f));
            for(int i=0;i<count;i++){
                V start=new V(x,0,z)+cross*((i+.5f)*spacing-span*.5f)-along*length*.5f;
                float height=variety==3?.14f:Rand(.29f,.44f);
                V edge=cross*spacing*(variety==3?.5f:.41f);
                V last=start,top=start+V.up*height;
                for(int j=1;j<=segments;j++){
                    V p=start+along*(length*j/segments);
                    V crown=p+V.up*(height*Rand(.76f,1.13f))+cross*Rand(-.07f,.07f);
                    var leaf=rice[Rand(0,1)<.18f?0:variety];
                    leaf.Quad(last-edge,top,crown,p-edge);
                    leaf.Quad(top,last+edge,p+edge,crown);
                    if(near){
                        for(int k=0;k<3;k++){
                            V root=V.Lerp(top,crown,Rand(0,1))-V.up*.093f;
                            Leaf(root,new V(Rand(-.14f,.14f),Rand(.17f,.37f),Rand(-.15f,.15f)),.043f,leaf);
                        }
                    }
                    last=p;top=crown;
                }
            }
        }
        foreach(int side in new[]{-1,1}){
            // Leave the service bay, office wings and roadside trees clear.
            for(int col=0;col<3;col++)
                for(int row=0;row<4;row++)
                    Plot(side*(32+20*col),8+20*row,20,20,(row+col+(side>0?1:0))%4,col<2&&row<2);
            for(int i=0;i<8;i++)
                Palm(new V(side*(i%2==0?42:62)+Rand(-.3f,.3f),-.12f,3+i*8+Rand(-2,2)),Rand(7,13));
            // Grass on the narrow roadside strip between the pavement and fields.
            Block(meadow,side*52,-.075f,-2.95f,60,.072f,1.86f);
            for(int i=0;i<1750;i++){
                V root=new(side*Rand(22,73),-.045f,Rand(-3.85f,-2.04f));
                float h=.15f+.51f*PerlinNoise(root.x*.34f,root.z);
                for(int j=0;j<4;j++)
                    Leaf(root,new V(Rand(-.18f,.18f),Rand(.12f,h),Rand(-.16f,.16f)),.022f,rice[j==2?1:3]);
            }
        }
        for(int i=-1;i<=1;i++){
            Plot(i*14,62,14,24,i+1,false);
            Plot(i*20,-52,20,18,2-i,false);
        }
        UnityEngine.Random.state=saved;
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
