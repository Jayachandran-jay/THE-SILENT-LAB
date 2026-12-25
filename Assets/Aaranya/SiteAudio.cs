using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    const float OutdoorLevel=.40f,IndoorLevel=.017f;
    AudioSource boots,gear,terminal;
    AudioClip[] steps;
    readonly AudioClip[] grassWalk=new AudioClip[5],grassRun=new AudioClip[5];
    readonly System.Collections.Generic.HashSet<Vector2Int> grassCells=new();
    static Vector2Int GrassCell(Vector3 p)=>new(FloorToInt(p.x*2),FloorToInt(p.z*2));
    void RegisterGrass(Vector3 p)=>grassCells.Add(GrassCell(p));
    AudioClip switchClick,lockTone,hinge,latch;
    float strideLeft=.38f;
    int stepIndex;
    bool wasInspecting;

    AudioSource Speaker(string label,Vector3 position,float range=0)
    {
        var source=new GameObject(label).AddComponent<AudioSource>();
        source.transform.SetParent(transform,false);
        source.transform.localPosition=position;
        source.playOnAwake=false;
        if(range>0){
            source.spatialBlend=1;
            source.minDistance=1;
            source.maxDistance=range;
            source.rolloffMode=AudioRolloffMode.Linear;
            source.dopplerLevel=0;
        }
        return source;
    }

    static AudioClip Sound(string id)=>Resources.Load<AudioClip>("SiteAudio/"+id);

    void StartAudio(){
        boots=Speaker("Boots",Vector3.zero);
        gear=Speaker("Equipment",Vector3.zero);
        terminal=Speaker("Access reader",new Vector3(2,2.1f,18.55f),6);
        steps=new AudioClip[8];
        for(int i=0;i<steps.Length;i++)steps[i]=Sound("Boot"+i);
        for(int i=0;i<grassWalk.Length;i++){
            grassWalk[i]=Sound("GrassWalk"+i);
            grassRun[i]=Sound("GrassRun"+i);
        }
        lockTone=Sound("Reader");
        switchClick=Sound("Switch");
        hinge=Sound("Hinge");
        latch=Sound("Latch");
        void Loop(AudioSource source,string clip,float level){
            source.clip=Sound(clip);
            source.loop=true;
            source.volume=level;
            if(source!=outsideSound)source.mute=!powered;
            if(source.clip)source.Play();
        }
        outsideSound=Speaker("Dusk",Vector3.zero);
        Loop(outsideSound,"Dusk",OutdoorLevel);
        var sump=Speaker("H-02 sump pumps",new Vector3(6.37f,1.32f,41.86f),5.5f);
        sump.pitch=.71f;
        Loop(sump,"Ballast",.105f);
        Loop(Speaker("Recorder fans",new Vector3(4,2,43),7),"Ballast",.072f);
        Loop(Speaker("Damaged fitting",new Vector3(-5,3,28),5),"Ballast",.038f);
        Loop(Speaker("Canopy ballast",new Vector3(0,4,17.7f),7),"Ballast",.055f);
    }

    void MovementAudio(){
        if(!boots)return;
        if(wasInspecting!=kit.inspect){
            gear.PlayOneShot(kit.inspect?hinge:latch,.55f);
            wasInspecting=kit.inspect;
        }
        if(reading||operating||activeShell!=null||panel||Cursor.lockState!=CursorLockMode.Locked)return;
        Vector3 velocity=player.velocity;velocity.y=0;
        float speed=velocity.magnitude;
        if(!player.isGrounded||speed<.15f)return;
        strideLeft-=speed*Time.deltaTime;
        if(strideLeft>0)return;
        strideLeft+=Lerp(1.07f,1.53f,InverseLerp(2.7f,5,speed));
        Vector3 pos=player.transform.position;
        bool porch=pos.z>19 || (pos.z>15.7f && Abs(pos.x)<4.5f);
        bool running=speed>3;
        float foot=stepIndex%2==0?-1:1;
        bool grass=!porch && grassCells.Contains(GrassCell(pos+player.transform.right*(foot*.13f)));
        boots.pitch=(porch?1.09f:grass?.94f:1f)+Rand(-.025f,.025f);
        boots.panStereo=foot*.095f;
        AudioClip stepSound=steps[stepIndex%steps.Length];
        if(stepSound)boots.PlayOneShot(stepSound,(running?.34f:.23f)*(grass?.59f:1));
        if(grass){
            var clips=running?grassRun:grassWalk;
            var brush=clips[stepIndex%clips.Length];
            if(brush)boots.PlayOneShot(brush,running?.24f:.15f);
        }
        TrackStep(pos,foot,grass,porch);
        stepIndex++;
    }
}
