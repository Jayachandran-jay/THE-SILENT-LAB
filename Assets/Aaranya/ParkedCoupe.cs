using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    void ParkCoupe(){
        // Longitudinal axis +X points toward the boot, +Z toward the gate.
        V origin=new(-3.18f,.004f,-7.48f);
        V P(float x,float y,float z)=>origin+new V(x,y,z);
        Surface Finish(string name,string tint,float gloss,float metal){
            var s=Make("Coupe / "+name,tint,gloss);
            s.mat.SetFloat("_Metallic",metal);
            s.mat.SetFloat("_Cull",0);
            return s;
        }
        var paint=Finish("Midnight petrol","203437",.79f,.55f);
        var bright=Finish("Polished trim","B6B4A7",.81f,.77f);
        var rubber=Finish("Tyres","171819",.18f,0);
        var tint=Finish("Smoked glass","263D48",.95f,.35f);
        // Premultiplied glass keeps sky reflections over the dark upholstery.
        tint.mat.SetFloat("_Surface",1);
        tint.mat.SetFloat("_SrcBlend",1);
        tint.mat.SetFloat("_DstBlend",10);
        tint.mat.SetFloat("_ZWrite",0);
        tint.mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        tint.mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        tint.mat.SetShaderPassEnabled("ShadowCaster",false);
        tint.mat.SetShaderPassEnabled("DepthOnly",false);
        tint.mat.SetShaderPassEnabled("DepthNormals",false);
        tint.mat.renderQueue=3000;
        tint.mat.color=new Color(.12f,.21f,.24f,.39f);
        var seat=Finish("Leather","392F27",.29f,0);
        var alloy=Finish("Graphite alloy","635E53",.51f,.62f);
        var lens=Finish("Tail lenses","8F1812",.68f,.1f);
        var amber=Finish("Indicators","DA7A25",.57f,.1f);
        var lamp=Finish("Headlamp glass","C3C4AD",.75f,.22f);
        void Box(Surface s,float x,float y,float z,float w,float h,float d)
            =>Block(s,origin.x+x,origin.y+y,origin.z+z,w,h,d);
        void Strip(Surface s,V a,V b,float r)=>Branch(a,b,r,s);
        var shadow=new Surface{mat=DustMaterial(mote,"Coupe / contact shade")};
        shadow.mat.SetColor("_BaseColor",new Color(.006f,.008f,.01f,1));
        surfaces.Add(shadow);
        void Shade(float x,float z,float w,float d){
            int k=shadow.pos.Count;
            shadow.Quad(P(x-w,.005f,z-d),P(x-w,.005f,z+d),P(x+w,.005f,z+d),P(x+w,.005f,z-d));
            shadow.uv[k]=Vector2.zero;shadow.uv[k+1]=Vector2.up;
            shadow.uv[k+2]=Vector2.one;shadow.uv[k+3]=Vector2.right;
        }
        Shade(-1,0,2.22f,1.42f);Shade(1,0,2.22f,1.42f);Shade(0,0,2,1.45f);
        Barrier(P(0,.52f,0),new V(4.66f,.95f,1.83f));
        Barrier(P(.18f,1.14f,0),new V(2.18f,.52f,1.46f));
        Box(rubber,0,.43f,0,4.48f,.42f,1.45f);
        // Sample the wheel cutouts and rolled shoulder along the same body rails.
        // Reverse winding on mirrored panels so both sides light from outside.
        void PanelSide(Surface mat,int facing,V a,V b,V c,V d){
            if(facing>0)mat.Quad(a,b,c,d);
            else mat.Quad(d,c,b,a);
        }
        V[] last=null;
        for(int i=0;i<=120;i++){
            float x=Lerp(-2.32f,2.32f,i/120f);
            float gap=Abs(Abs(x)-1.42f);
            float cut=gap<.405f?.35f+Sqrt(.405f*.405f-gap*gap):.205f;
            float end=SmoothStep(0,1,InverseLerp(1.88f,2.32f,Abs(x)));
            float w=.925f-.076f*end+.022f*Exp(-gap*gap*6);
            float h=.91f+.036f*x-.055f*end+.035f*Exp(-gap*gap*5);
            V[] rail={P(x,cut,w-.065f),P(x,Lerp(cut,h,.34f),w-.012f),
                P(x,h-.085f,w),P(x,h-.028f,w-.025f),P(x,h,w-.103f),P(x,h+.018f,0)};
            foreach(int side in new[]{-1,1}){
                V Mirror(V p)=>new V(p.x,p.y,origin.z+side*(p.z-origin.z));
                if(last!=null){
                    for(int j=0;j<5;j++)
                        PanelSide(paint,side,Mirror(last[j]),Mirror(rail[j]),Mirror(rail[j+1]),Mirror(last[j+1]));
                    if(gap<.405f&&Abs(Abs(last[0].x-origin.x)-1.42f)<.405f){
                        V a=Mirror(last[0]),b=Mirror(rail[0]);
                        Strip(paint,a,b,.016f);
                        V inset=V.forward*side*.18f;
                        rubber.Quad(a,b,b-inset,a-inset);
                    }
                }
            }
            last=rail;
        }
        // Rear bench, dashboard, steering rim and column.
        Box(rubber,-.72f,.952f,0,.32f,.09f,1.49f);
        Box(seat,.788f,1.016f,0,.17f,.117f,1.31f);
        Box(rubber,-.308f,1.291f,0,.047f,.061f,.234f);
        Strip(rubber,P(-.27f,1.35f,0),P(-.309f,1.29f,0),.013f);
        V Hub(float angle)=>P(-.467f+.051f*Sin(angle),1.018f+.142f*Sin(angle),-.398f+.151f*Cos(angle));
        V centre=P(-.467f,1.018f,-.398f);
        for(int i=0;i<36;i++){
            Strip(rubber,Hub(i*PI/18),Hub((i+1)*PI/18),.014f);
            if(i%12==0)Strip(alloy,centre,Hub(i*PI/18),.015f);
        }
        Strip(rubber,centre,P(-.72f,.943f,-.398f),.038f);
        // Cabin, window surrounds and quarter lights.
        V[] roof={new(-1.02f,.88f,.79f),new(-.38f,1.344f,.685f),
            new(-.23f,1.38f,.68f),new(.47f,1.384f,.68f),new(.69f,1.35f,.693f),
            new(1.59f,.969f,.786f)};
        for(int i=1;i<roof.Length;i++){
            V a=roof[i-1],b=roof[i];
            V Edge(V v,int side)=>P(v.x,v.y,side*v.z);
            var skin=i==1||i==5?tint:paint;
            skin.Quad(Edge(a,1),Edge(b,1),Edge(b,-1),Edge(a,-1));
            if(skin==tint)foreach(V v in new[]{a,b})Strip(bright,Edge(v,-1),Edge(v,1),.013f);
        }
        foreach(int s in new[]{-1,1}){
            float seatZ=s*.398f;
            Box(seat,.275f,.997f,seatZ,.155f,.32f,.492f);
            for(int i=-2;i<=2;i++)Box(seat,.187f,1.026f,seatZ+i*.081f,.04f,.211f,.073f);
            foreach(int post in new[]{-1,1})
                Strip(bright,P(.276f,1.14f,seatZ+post*.088f),P(.276f,1.209f,seatZ+post*.088f),.008f);
            Box(seat,.28f,1.244f,seatZ,.126f,.117f,.314f);
            Strip(rubber,P(-.93f,.96f,seatZ+.21f),P(-.883f,.996f,seatZ-.22f),.01f);
            Strip(alloy,P(-.99f,.907f,seatZ+.28f),P(-.904f,.98f,seatZ),.008f);
            // Pressed bonnet lines and fluted tail lenses.
            Strip(paint,P(-2.136f,.822f,s*.48f),P(-1.039f,.899f,s*.412f),.014f);
            for(int i=0;i<12;i++)Box(lens,2.372f,.715f,s*(.431f+i*.032f),.008f,.128f,.009f);
            V Side(float x,float y)=>P(x,y,s*(.805f-(y-.89f)*.255f));
            V a=Side(-1.02f,.87f),b=Side(-.38f,1.344f),c=Side(.69f,1.35f),d=Side(1.59f,.96f);

            PanelSide(paint,-s,b,Side(-.23f,1.38f),Side(.47f,1.384f),c);
            V Window(float x,float y)=>Side(x,y)+V.forward*s*.013f;
            V[] win={Window(-.91f,.916f),Window(-.34f,1.314f),Window(.52f,1.316f),Window(1.11f,.989f)};
            V[] surround={a,b,c,d};
            for(int k=0;k<4;k++){
                int next=(k+1)%4;
                PanelSide(paint,-s,surround[k],surround[next],win[next],win[k]);
            }
            PanelSide(tint,-s,win[0],win[1],win[2],win[3]);
            for(int i=0;i<4;i++)Strip(bright,win[i],win[(i+1)%4],.012f);
            Strip(bright,Window(.31f,.961f),Window(.34f,1.316f),.018f);
            Strip(paint,a,b,.038f);Strip(paint,c,d,.036f);
            Strip(bright,P(-.978f,.253f,s*.884f),P(.98f,.253f,s*.884f),.016f);
            foreach(float x in new[]{-.89f,.37f}){
                Strip(rubber,P(x,.26f,s*.886f),P(x,.56f,s*.925f),.006f);
                Strip(rubber,P(x,.56f,s*.925f),P(x,.82f+x*.036f,s*.939f),.006f);
            }
            Box(bright,.19f,.772f,s*.944f,.173f,.026f,.029f);
            Strip(bright,Side(-.77f,.926f),P(-.75f,1,s*1.01f),.021f);
            Box(paint,-.754f,1.025f,s*1.018f,.097f,.092f,.18f);
            Box(bright,-.702f,1.025f,s*1.018f,.009f,.071f,.151f);
            Strip(bright,P(2.03f,.235f,s*.51f),P(2.38f,.235f,s*.51f),.046f);
            for(int j=0;j<3;j++)Box(lens,2.347f,.715f,s*(.48f+j*.13f),.044f,.145f,.105f);
            Box(amber,-2.346f,.387f,s*.65f,.026f,.064f,.207f);
            // Twin circular lamps with chrome rings.
            foreach(float offset in new[]{.507f,.716f})
                for(int i=0;i<32;i++){
                    V L(int k,float r)=>P(-2.355f,.607f+r*Sin(k*PI/16),s*offset+r*Cos(k*PI/16));
                    PanelSide(bright,1,L(i,.098f),L(i+1,.098f),L(i+1,.082f),L(i,.082f));
                    PanelSide(lamp,1,L(i,.082f),L(i+1,.082f),L(i,0),L(i,0));
                }
            Box(bright,s*2.32f,.465f,0,.126f,.079f,1.77f);
            Box(paint,s*2.27f,s>0?.58f:.51f,0,.1f,s>0?.69f:.53f,1.59f);
            Box(rubber,s*2.328f,s>0?.71f:.606f,0,.022f,s>0?.25f:.207f,1.65f);
            Box(lamp,s*2.349f,s>0?.693f:.37f,0,.024f,.127f,.448f);
            var plate=new GameObject("TN registration",typeof(RectTransform),typeof(Canvas));
            plate.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            var frame=(RectTransform)plate.transform;
            frame.SetParent(transform,false);
            frame.SetPositionAndRotation(P(s*2.364f,s>0?.693f:.37f,0),Quaternion.Euler(0,-s*90,0));
            frame.localScale=V.one*.001f;
            frame.sizeDelta=new Vector2(442,120);
            var number=new GameObject("Registration",typeof(RectTransform),typeof(UnityEngine.UI.Text)).GetComponent<UnityEngine.UI.Text>();
            number.rectTransform.SetParent(frame,false);
            number.rectTransform.sizeDelta=frame.sizeDelta;
            number.font=Resources.Load<Font>("DejaVuSansMono");
            number.alignment=TextAnchor.MiddleCenter;
            number.fontSize=55;number.color=C("171C20");number.text="TN 38 K 0303";
            foreach(float x in new[]{-1.42f,1.42f}){
                Shade(x,s*.803f,.48f,.33f);
                V Rim(float k,float r,float z)=>P(x+r*Cos(k*PI/24),.35f+r*Sin(k*PI/24),s*z);
                void Ring(Surface mat,float a,float b,float z,float depth){
                    for(int k=0;k<48;k++)
                        PanelSide(mat,s,Rim(k,a,z),Rim(k+1,a,z),Rim(k+1,b,depth),Rim(k,b,depth));
                }
                Ring(rubber,0,.32f,.68f,.68f);
                Ring(rubber,.32f,.35f,.68f,.707f);
                for(int band=0;band<4;band++){
                    float z=.707f+band*.044f;
                    Ring(rubber,.342f,.35f,z,z+.004f);
                    Ring(rubber,.35f,.35f,z+.004f,z+.04f);
                    Ring(rubber,.35f,.342f,z+.04f,z+.044f);
                }
                Ring(rubber,.288f,.296f,.921f,.921f);
                Ring(rubber,.35f,.318f,.883f,.916f);
                Ring(rubber,.318f,.23f,.916f,.92f);
                Ring(bright,.23f,.211f,.92f,.924f);
                Ring(alloy,.211f,.193f,.924f,.885f);
                Ring(rubber,.193f,0,.885f,.885f);
                for(int k=0;k<5;k++){
                    float t=k*9.6f;
                    PanelSide(alloy,-s,Rim(t-2,.052f,.93f),Rim(t+2,.052f,.93f),Rim(t+.86f,.21f,.91f),Rim(t-.86f,.21f,.91f));
                    Strip(bright,Rim(t,.048f,.924f),Rim(t,.048f,.941f),.01f);
                }
                Ring(alloy,.067f,0,.932f,.932f);
                Ring(bright,.031f,0,.94f,.94f);
            }
        }
        for(int i=0;i<6;i++)Box(alloy,-2.343f,.53f+i*.03f,0,.01f,.009f,.79f);
    }
}
