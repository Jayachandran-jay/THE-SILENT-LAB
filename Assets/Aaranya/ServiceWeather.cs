using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    Texture2D bayMoss,baySand;
    void WeatherBay(){
        // Separate opacity maps for vertical runoff and grit swept to the slab edges.
        const int n=384;
        var moss=new Color32[n*n];
        var sand=new Color32[n*n];
        var dark=C("17261B");var olive=C("626636");
        var soil=C("503C2B");var dust=C("B49969");
        for(int j=0;j<n;j++)for(int i=0;i<n;i++){
            float x=i/(n-1f),y=j/(n-1f);
            float grain=Rand(0,1);
            float f=PerlinNoise(x*11,y*6)*.49f+PerlinNoise(x*41,y*22)*.32f+PerlinNoise(x*161,y*94)*.19f;
            float streak=PerlinNoise(x*96,2+y*3);
            float damp=1.1f*Exp(-y*5)+(.36f+streak)*Exp((y-1)*6);
            var c=Color.Lerp(dark,olive,Clamp01(f*1.7f+grain*.36f-.62f));
            c.a=Clamp01((damp+f+streak*.21f+grain*.15f-.96f)*2.8f)*.85f;
            moss[j*n+i]=c;
            float edge=Min(Min(x,1-x),Min(y,1-y));
            c=Color.Lerp(soil,dust,Clamp01(f*.8f+grain*.56f));
            c.a=Clamp01((f+.61f*Exp(-edge*11)+grain*.22f-.63f)*2.1f)*.9f;
            sand[j*n+i]=c;
        }
        Texture2D Map(Color32[] pixels){
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
        }
        bayMoss=Map(moss);baySand=Map(sand);
        Surface Film(Texture2D tex,string title){
            var layer=new Surface{mat=DustMaterial(tex,title)};
            layer.mat.SetFloat("_Cull",0);surfaces.Add(layer);return layer;
        }
        var stain=Film(bayMoss,"Service bay / algae");
        var grit=Film(baySand,"Service bay / sand");
        var film=Film(residue,"Diesel / accumulated dust");
        void Patch(Surface layer,V p,V u,V v){
            int k=layer.pos.Count;
            layer.Quad(p,p+v,p+v+u,p+u);
            layer.uv[k]=Vector2.zero;layer.uv[k+1]=Vector2.up;
            layer.uv[k+2]=Vector2.one;layer.uv[k+3]=Vector2.right;
        }
        foreach(int side in new[]{-1,1}){
            Patch(stain,new(8.45f,0,10.88f+side*.144f),V.right*8.4f,V.up*2.945f);
            Patch(stain,new(9.55f+side*.144f,0,13.36f),V.forward*5.96f,V.up*2.945f);
            Patch(film,new(13.03f+side*1.544f,.36f,14.72f),V.forward*1.48f,V.up*1.45f);
        }
        Patch(grit,new(9.725f,.044f,11.05f),V.right*5.35f,V.forward*3.44f);
        Patch(grit,new(11.25f,.136f,14.455f),V.right*3.56f,V.forward*2.01f);
        Patch(film,new(11.49f,.36f,14.716f),V.right*3.08f,V.up*1.45f);
        Patch(grit,new(11.42f,1.904f,14.68f),V.right*3.22f,V.forward*1.56f);
        var dry=new[]{Make("Tamarind litter","604123"),Make("Dry ochre leaves","99612D"),Make("Fallen green leaves","55542D")};
        foreach(var s in dry)s.mat.SetFloat("_Cull",0);
        void Litter(float x,float y,float z){
            var m=dry[Random.Range(0,3)];
            float t=Rand(0,2*PI),l=Rand(.045f,.146f);
            V a=new(x,y+.003f,z),u=new V(Cos(t),0,Sin(t))*l,v=V.Cross(u,V.up)*Rand(.12f,.24f);
            V b=a+u*.43f+V.up*Rand(.004f,.018f),c=a+u+V.up*Rand(0,.025f);
            m.Quad(a,b+v,c,b);m.Quad(a,b,c,b-v);
        }
        for(int i=0;i<280;i++){
            float x=Rand(9.85f,14.93f),z=Rand(11.17f,14.32f);
            if(i%3==0)z=11.16f+Pow(Rand(0,1),3)*.8f;
            if(i%3==1)z=14.31f-Pow(Rand(0,1),3)*.67f;
            Litter(x,.045f,z);
            if(i<36)Litter(Rand(11.56f,14.5f),1.906f,Rand(14.84f,16.06f));
            if(i<45)Litter(Rand(11.36f,14.66f),.137f,14.55f);
        }
        var earth=Make("Wind piled grit","94744D",.04f,"concrete_floor_02");
        for(int i=0;i<430;i++){
            float x=Rand(9.81f,15),z=i%2==0?11.05f:14.43f;
            float r=Rand(.005f,.038f);
            Block(i%4==0?stone:earth,x,.047f,z+(i%2==0?1:-1)*Pow(Rand(0,1),2)*.69f,r,r*.51f,r*.69f);
        }
    }
}
