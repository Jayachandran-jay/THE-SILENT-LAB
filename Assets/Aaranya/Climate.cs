using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    Material weatherSky,driveSurface,roadSurface;
    Light daylight;
    float weatherClock,wetness=.68f,nextThunder,nextDrip,nextSteps;
    ParticleSystem shower;
    AudioSource rainfall,thunder,drain,stepsAway,turbine;
    AudioClip rainLoop,rumble,drop;
    Transform[] crowns;
    int footIndex;
    static AudioClip Effect(string name,float seconds,int type){
        const int rate=22050;
        var data=new float[(int)(rate*seconds)];
        var noise=new System.Random(370+type);
        float slow=0,mid=0;
        for(int i=0;i<data.Length;i++){
            float t=(float)i/rate;
            float sample=(float)noise.NextDouble()*2-1;
            slow+=.024f*(sample-slow);mid+=.26f*(sample-mid);
            float env=Clamp01((seconds-t)*12);
            if(type==0)data[i]=.38f*mid+.12f*sample+.3f*slow;
            if(type==1)data[i]=Clamp(slow*3.4f+mid*.11f,-1,1)*Min(1,t*8)*Exp(-.67f*t)*env;
            if(type==2)data[i]=(.52f*Sin(2*PI*(545*t+1870*t*t))+.26f*mid)*Exp(-26*t)*Min(1,t*420);
        }
        var clip=AudioClip.Create(name,data.Length,1,rate,false);
        clip.SetData(data,0);return clip;
    }
    void BuildClimate(){
        rainLoop=Effect("Monsoon",4,0);rumble=Effect("Thunder",5,1);drop=Effect("Pipe drip",.4f,2);
        rainfall=Speaker("Rainfall",V.zero);rainfall.clip=rainLoop;rainfall.loop=true;rainfall.volume=0;rainfall.Play();
        thunder=Speaker("Thunder over fields",new V(14,12,-8),82);
        drain=Speaker("Drain runoff",HatchCentre+V.down,10);
        stepsAway=Speaker("Footsteps beyond partition",new V(-4,1,30),17);
        turbine=Speaker("B2 ventilation",HatchCentre+V.down*1.9f,11);
        turbine.clip=Sound("Diesel");turbine.pitch=.56f;turbine.loop=true;turbine.volume=0;turbine.Play();
        nextDrip=Time.time+3;nextSteps=Time.time+16;
        var go=new GameObject("Monsoon shower");
        go.transform.SetParent(transform,false);
        shower=go.AddComponent<ParticleSystem>();
        shower.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=shower.main;main.maxParticles=3300;main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.startColor=new Color(.77f,.87f,1,.68f);main.startSize=.031f;
        var emission=shower.emission;emission.enabled=false;
        var shape=shower.shape;shape.enabled=false;
        var rend=shower.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial=airborne;rend.renderMode=ParticleSystemRenderMode.Stretch;
        rend.velocityScale=.023f;rend.lengthScale=1.4f;
        rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        shower.Play();
        crowns=new Transform[foliage.Length];
        for(int i=0;i<crowns.Length;i++)crowns[i]=transform.Find(foliage[i].mat.name);
        foreach(var s in surfaces){
            if(s.mat.name=="Rain soaked drive")driveSurface=s.mat;
            if(s.mat.name=="Weathered tar")roadSurface=s.mat;
        }
    }
    float dropsDue;
    void ClimateTick(){
        weatherClock+=Time.deltaTime;
        float storm=SmoothStep(0,1,InverseLerp(-.33f,.7f,Sin(weatherClock*PI/60)));
        float inside=SmoothStep(0,1,InverseLerp(17,23,player.transform.position.z));
        wetness=MoveTowards(wetness,storm,Time.deltaTime*(storm>wetness?.09f:.016f));
        if(daylight){
            daylight.intensity=Lerp(1.58f,.54f,storm);
            daylight.color=Color.Lerp(C("FFE0AB"),C("BCCFED"),storm);
        }
        weatherSky.color=Color.Lerp(C("FFECD4"),C("8996AB"),storm);
        weatherSky.mainTextureOffset=new Vector2(weatherClock*.002f,0);
        RenderSettings.fogColor=Color.Lerp(C("B6C3CB"),C("697989"),storm);
        cam.backgroundColor=RenderSettings.fogColor;
        RenderSettings.fogDensity=Lerp(.011f+.011f*storm,.006f,inside);
        if(driveSurface)driveSurface.SetFloat("_Smoothness",Lerp(.28f,.8f,wetness));
        if(roadSurface)roadSurface.SetFloat("_Smoothness",Lerp(.23f,.69f,wetness));
        for(int i=0;i<crowns.Length;i++)if(crowns[i])
            crowns[i].localPosition=V.right*((.014f+.054f*storm)*Sin(weatherClock*1.85f+i*.41f));
        rainfall.volume=storm*Lerp(.44f,.045f,inside);
        turbine.volume=powered?(hatchBroken?.21f:.085f):0;
        if(Time.time>=nextDrip){
            drain.pitch=Random.Range(.82f,1.17f);drain.PlayOneShot(drop,.55f);
            nextDrip=Time.time+Random.Range(1.1f,4.4f);
        }
        if(Time.time>=nextSteps&&inside>.9f&&!ending){
            stepsAway.transform.position=new V(player.transform.position.x>0?-4:4,1,player.transform.position.z>34?32:35);
            stepsAway.PlayOneShot(steps[footIndex],.18f);
            footIndex=(footIndex+1)%3;
            nextSteps=Time.time+(footIndex==0?Random.Range(32,63):.59f);
        }
        if(storm>.8f&&Time.time>nextThunder){
            thunder.PlayOneShot(rumble,.47f);nextThunder=Time.time+Random.Range(32,54);
        }
        dropsDue+=Min(Time.deltaTime,.06f)*storm*3400;
        while(dropsDue>=1){
            dropsDue--;
            V p=player.transform.position+new V(Random.Range(-11f,11f),0,Random.Range(-11f,11f));
            if(p.z>18.3f&&Abs(p.x)<22||p.z>15&&Abs(p.x)<5)continue;
            p.y=10;
            shower.Emit(new ParticleSystem.EmitParams{position=p,velocity=new V(1.25f,-14,0),startLifetime=.71f},1);
        }
    }
    void ReleaseClimate(){
        Destroy(rainLoop);Destroy(rumble);Destroy(drop);
    }
}
