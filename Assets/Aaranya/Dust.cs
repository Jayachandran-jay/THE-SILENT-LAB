using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public sealed partial class Courtyard
{
    Texture2D residue, mote;
    Material airborne;

    Material DustMaterial(Texture2D map,string label,bool particles=false)
    {
        var shader=particles?Shader.Find("Universal Render Pipeline/Particles/Unlit"):null;
        var m=new Material(shader?shader:Shader.Find("Universal Render Pipeline/Unlit")){name=label};
        m.SetTexture("_BaseMap",map);
        m.SetFloat("_Surface",1);
        m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite",0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType","Transparent");
        m.renderQueue=(int)RenderQueue.Transparent;
        m.SetShaderPassEnabled("ShadowCaster",false);
        m.SetShaderPassEnabled("DepthOnly",false);
        m.SetShaderPassEnabled("DepthNormals",false);
        return m;
    }

    void SettledDust()
    {
        const int size=512;
        var pixels=new Color32[size*size];
        Color ochre=C("968365"),soot=C("332F27");
        for(int j=0;j<size;j++)for(int i=0;i<size;i++){
            float x=i/(size-1f),y=j/(size-1f);
            float patch=PerlinNoise(x*9,y*5)*.6f+PerlinNoise(x*37,y*23)*.4f;
            float runoff=PerlinNoise(x*96,3+y*2);
            float grit=Rand(0,1);
            float edge=Min(Min(x,1-x)*1.7f,Min(y,1-y));
            float rim=Exp(-edge*16);
            float streak=Clamp01((runoff-.48f)*4)*Pow(y,3);
            Color c=Color.Lerp(soot,ochre,Clamp01((patch-.32f)*3+.22f*grit-streak));
            c.a=Clamp((.045f+rim*.4f+streak*.34f+Max(0,patch-.45f)*.72f)*(.45f+grit),0,.68f);
            pixels[j*size+i]=c;
        }
        residue=new Texture2D(size,size,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
        residue.SetPixels32(pixels);residue.Apply(true,true);
        var layer=new Surface{mat=DustMaterial(residue,"Windblown silt")};
        surfaces.Add(layer);
        void Coat(float x,float y,float z,float w,float h){
            V p=new(x,y,z),a=V.right*w*.5f,b=V.up*h*.5f;
            layer.Quad(p-a-b,p-a+b,p+a+b,p+a-b);
            int n=layer.uv.Count-4;
            float left=Rand(0,1)>.5f?1:0;
            layer.uv[n]=new(left,0);layer.uv[n+1]=new(left,1);
            layer.uv[n+2]=new(1-left,1);layer.uv[n+3]=new(1-left,0);
        }
        Coat(0,9.43f,18.362f,11,2.40625f);
        Coat(-5.28f,1.77f,-2.728f,2.36f,1.77f);
        Coat(5.495f,1.65f,-2.858f,3.04f,1.52f);
        Coat(0,9.45f,18.49f,22,3.1f);
        Coat(-9,6,17.79f,3.8f,12);
        Coat(-9,6,17.71f,2.6f,11);
        Coat(0,4.54f,15.642f,10,.42f);
        Coat(-5.28f,1.55f,-2.61f,2.72f,3.1f);
        for(int side=-1;side<=1;side+=2){
            Coat(side*3.68f,2.52f,16.506f,.6f,3.6f);
            Coat(side*6.1f,3.95f,18.852f,.46f,7.9f);
        }
        for(int i=-17;i<=17;i++)
            Coat(i*1.22f,Abs(i)<=2?6.47f:4.31f,19.32f,1.2f,Abs(i)<=2?2.83f:7.12f);
    }

    void FloatingDust()
    {
        mote=new Texture2D(32,32,TextureFormat.RGBA32,true);
        for(int y=0;y<32;y++)for(int x=0;x<32;x++){
            float r=new Vector2(x-15.5f,y-15.5f).magnitude/15;
            mote.SetPixel(x,y,new Color(1,.91f,.74f,.46f*Pow(Clamp01(1-r*r),3)));
        }
        mote.Apply(true,true);
        airborne=DustMaterial(mote,"Suspended dust",true);
        var obj=new GameObject("Entrance dust");
        obj.transform.SetParent(transform,false);
        obj.transform.localPosition=new(-1,2.25f,10);
        var ps=obj.AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;
        main.loop=true;main.duration=14;main.prewarm=true;main.maxParticles=650;
        main.startLifetime=new ParticleSystem.MinMaxCurve(7,13);
        main.startSize=new ParticleSystem.MinMaxCurve(.008f,.032f);
        main.startSpeed=0;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new(12,3.7f,16);
        var emission=ps.emission;emission.rateOverTime=52;
        var drift=ps.velocityOverLifetime;drift.enabled=true;
        drift.x=new ParticleSystem.MinMaxCurve(.06f,.22f);
        drift.y=new ParticleSystem.MinMaxCurve(-.065f,.012f);
        drift.z=new ParticleSystem.MinMaxCurve(-.08f,.08f);
        var noise=ps.noise;noise.enabled=true;noise.strength=.085f;noise.frequency=.55f;noise.scrollSpeed=.17f;
        var fade=ps.colorOverLifetime;fade.enabled=true;
        var g=new Gradient();
        g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.22f),new GradientAlphaKey(1,.73f),new GradientAlphaKey(0,1)});
        fade.color=g;
        var renderer=ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=airborne;renderer.maxParticleSize=.009f;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        ps.Play();
        var interior=Instantiate(ps,transform);
        interior.name="Dust in security wing";
        interior.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        interior.transform.localPosition=new(0,2.27f,34.4f);
        var box=interior.shape;box.scale=new(18.6f,2.32f,18.9f);
        var particles=interior.main;particles.maxParticles=1500;
        particles.startSize=new ParticleSystem.MinMaxCurve(.006f,.025f);
        var amount=interior.emission;amount.rateOverTime=139;
        interior.Play();
    }
}
