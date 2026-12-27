using UnityEngine;
using UnityEngine.InputSystem;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    bool powered,operating,starting;
    float pull,leverView,powerNotice;
    Transform lever,handle;
    Canvas readerCanvas;
    AudioSource motorSound;
    Light[] buildingLights;
    readonly System.Collections.Generic.List<Material> poweredSurfaces=new();
    const float ServiceOffset=5.6f;
    static readonly V LeverCentre=new(7+ServiceOffset,1.36f,14.58f);
    bool dragging;
    float dragY,dragStart;

    readonly System.Collections.Generic.Dictionary<Material,Color> liveTints=new();
    Transform stopCap;
    static readonly V StopPoint=new(13.15f,1.24f,14.61f);
    bool ByStop(){
        if(!cam||!kit||kit.inspect||leverView>0||!powered)return false;
        V toward=StopPoint-cam.transform.position;
        return toward.z>0&&toward.magnitude<2.1f&&V.Dot(cam.transform.forward,toward.normalized)>.8f;
    }
    bool pressingStop;
    float stopElapsed;
    void AnimateStop(){
        // Reach, depress the spring-loaded switch, then withdraw from the latched cap.
        stopElapsed+=Time.deltaTime;
        float t=stopElapsed;
        float lean=SmoothStep(0,1,InverseLerp(0,.32f,t))*(1-SmoothStep(0,1,InverseLerp(.77f,1.12f,t)));
        float reach=SmoothStep(0,1,InverseLerp(.08f,.46f,t))*(1-SmoothStep(0,1,InverseLerp(.69f,1.04f,t)));
        float travel=SmoothStep(0,1,InverseLerp(.46f,.60f,t));
        stopCap.localPosition=StopPoint+V.forward*(.045f*travel);
        if(powered && t>=.60f)StopDiesel();

        V eye=StopPoint+new V(-.22f,.31f,-.55f);
        cam.transform.position=V.Lerp(player.transform.TransformPoint(V.up*1.64f),eye,lean);
        cam.transform.rotation=Quaternion.Slerp(player.transform.rotation*Quaternion.Euler(pitch,0,0),
            Quaternion.LookRotation(StopPoint+V.up*.075f-eye),lean);
        cam.fieldOfView=Lerp(walkingFov,58,lean);
        kit.SetReaderBadgeHidden(t<1.04f);
        // Cylinder height is twice its local Y scale, with the front facing -Z.
        V contact=stopCap.position-stopCap.up*stopCap.localScale.y;
        if(V.Dot(stopCap.up,V.forward)<0)contact=stopCap.position+stopCap.up*stopCap.localScale.y;
        kit.TouchReader(reach,contact,stopping:true);
        if(t>=1.12f)pressingStop=false;
    }
    void StopDiesel(){
        powered=false;
        powerNotice=0;
        StopPairing();
        signal.PowerOff();
        motorSound.Stop();
        terminal.Stop();
        gear.PlayOneShot(switchClick,.6f);
        foreach(var l in buildingLights)if(l)l.enabled=false;
        foreach(var mat in poweredSurfaces){
            mat.DisableKeyword("_EMISSION");
            mat.color=C("080B0D");
        }
        foreach(var src in GetComponentsInChildren<AudioSource>())
            if(src.clip==Sound("Ballast"))src.mute=true;
        foreach(var f in feeds)f.camera.enabled=false;
        readerCanvas.gameObject.SetActive(false);
        deskShell.entry=deskShell.last="";
        deskShell.lines.Clear();
        if(laptopShell.lines.Count>0)laptopShell.lines.Add("FIELD-03: Site link lost.");
        stopCap.localPosition=StopPoint+V.forward*.045f;
    }
    void BuildGenerator(){
        var casing=Make("Diesel ochre","C98B32",.23f,"plastered_wall_02");
        var grip=Make("Isolator grip","F85D21",.37f);
        // Offset walls form a service bay, open along the west side.
        Block(wall,12.65f,1.48f,10.88f,8.4f,2.96f,.28f,true);
        Block(stone,12.65f,3,10.88f,8.5f,.11f,.38f);
        Block(wall,9.55f,1.48f,16.34f,.28f,2.96f,5.96f,true);
        Block(stone,9.55f,3,16.34f,.37f,.11f,6);
        Block(stone,12.4f,.018f,12.77f,5.35f,.044f,3.44f);
        Block(stone,ServiceOffset+7.43f,.067f,15.46f,3.56f,.13f,2.01f,true);
        Block(steel,ServiceOffset+7.43f,.245f,15.46f,3.18f,.24f,1.59f,true);
        Block(casing,ServiceOffset+7.43f,1.09f,15.46f,3.08f,1.46f,1.48f,true);
        Block(steel,ServiceOffset+7.43f,1.855f,15.46f,3.22f,.09f,1.56f);
        Block(black,ServiceOffset+8.29f,1.13f,14.69f,1.06f,1.11f,.075f);
        for(int j=0;j<15;j++)Block(steel,ServiceOffset+8.29f,.63f+j*.07f,14.63f,1,.037f,.072f);
        for(int j=0;j<10;j++)Block(steel,ServiceOffset+6.21f,.72f+j*.083f,14.691f,.34f,.045f,.082f);
        for(int i=-1;i<=1;i+=2){
            Block(steel,ServiceOffset+7.43f+i*1.57f,1.08f,14.77f,.085f,1.51f,.16f);
            Block(steel,ServiceOffset+7+i*.315f,1.36f,14.62f,.034f,.69f,.12f);
        }
        Block(steel,ServiceOffset+7,1.36f,14.666f,.62f,.72f,.09f);
        Block(black,ServiceOffset+7,1.36f,14.61f,.084f,.53f,.036f);
        Block(steel,ServiceOffset+7,.749f,14.68f,.94f,.28f,.089f);
        Sign("DieselPlate",ServiceOffset+7,.75f,14.611f,.86f,.2064f);
        Branch(new(ServiceOffset+8.43f,1.86f,15.85f),new(ServiceOffset+8.43f,2.57f,15.85f),.095f,rust);
        Branch(new(ServiceOffset+8.43f,2.57f,15.85f),new(ServiceOffset+8.76f,2.57f,15.85f),.093f,steel);
        for(int i=0;i<2;i++){
            float x=ServiceOffset+6.42f+i*.22f;
            Branch(new(x,.31f,16),new(x,.31f,19.12f),.06f,black);
            Branch(new(x,.31f,19.12f),new(x,2.9f,19.12f),.06f,steel);
        }
        var stopPaint=Make("Stop button","BB2014",.42f);
        Block(black,13.15f,1.24f,14.69f,.285f,.296f,.075f);
        var bezel=FixturePiece(transform,casing,new(13.15f,1.24f,14.636f),new(.232f,.021f,.232f),PrimitiveType.Cylinder);
        bezel.localRotation=Quaternion.Euler(90,0,0);
        stopCap=FixturePiece(transform,stopPaint,StopPoint+V.forward*.045f,new(.166f,.054f,.166f),PrimitiveType.Cylinder);
        stopCap.localRotation=bezel.localRotation;
        Sign("DieselStop",13.15f,1.483f,14.623f,.244f,.088f);
        lever=new GameObject("Generator isolator").transform;
        lever.SetParent(transform,false);lever.position=LeverCentre;
        Transform Piece(V pos,V size,Surface material){
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.GetComponent<Collider>().enabled=false;
            obj.transform.SetParent(lever,false);
            obj.transform.localPosition=pos;obj.transform.localScale=size;
            obj.GetComponent<Renderer>().sharedMaterial=material.mat;
            return obj.transform;
        }
        Piece(new(0,0,-.137f),new(.047f,.049f,.274f),stone);
        handle=Piece(new(0,0,-.263f),new(.328f,.072f,.077f),grip);
        lever.localRotation=Quaternion.Euler(54,0,0);
        motorSound=Speaker("Diesel standby",new V(ServiceOffset+7.5f,1.1f,15),11);
        motorSound.clip=Sound("Diesel");motorSound.loop=true;motorSound.volume=.24f;
        buildingLights=GetComponentsInChildren<Light>();
        foreach(var l in buildingLights)l.enabled=false;
        foreach(var s in surfaces)if(s.mat.IsKeywordEnabled("_EMISSION")){
            poweredSurfaces.Add(s.mat);
            liveTints[s.mat]=s.mat.color;
            s.mat.color=C("080B0D");
            s.mat.DisableKeyword("_EMISSION");
        }
        red.mat.color=C("301D1A");
        readerCanvas.gameObject.SetActive(false);
    }
    bool ByLever(){
        V p=player.transform.position;
        return !powered && p.z<14.64f && (new Vector2(p.x-LeverCentre.x,p.z-14.4f)).sqrMagnitude<3.61f;
    }
    void LeverInput(Keyboard k,Mouse mouse){
        if(starting)return;
        if(k.escapeKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame){
            operating=dragging=false;Capture(true);return;
        }
        bool keyboard=k.sKey.isPressed||k.downArrowKey.isPressed;
        if(keyboard){
            dragging=false;
            pull=MoveTowards(pull,1,Time.unscaledDeltaTime*1.32f);
        }else if(mouse.leftButton.isPressed||mouse.leftButton.wasReleasedThisFrame){
            float y=mouse.position.ReadValue().y;
            if(!dragging&&mouse.leftButton.isPressed){
                dragging=true;dragY=y;dragStart=pull;
            }
            if(dragging){
                pull=Clamp01(dragStart+(dragY-y)/Max(60,Screen.height*.22f));
                if(mouse.leftButton.wasReleasedThisFrame)dragging=false;
            }
        }else dragging=false;
        if(pull>=.96f)StartCoroutine(StartDiesel());
    }
    System.Collections.IEnumerator StartDiesel(){
        starting=true;pull=1;
        motorSound.PlayOneShot(latch,1);
        yield return new WaitForSeconds(.39f);
        motorSound.pitch=.57f;motorSound.Play();
        for(float t=0;t<1;t+=Time.deltaTime*1.6f){
            motorSound.pitch=Lerp(.57f,1,t);yield return null;
        }
        motorSound.pitch=1;
        EnableSitePower();
        terminal.PlayOneShot(lockTone,.5f);
        powerNotice=Time.time+4;
    }
    void EnableSitePower(){
        foreach(var l in buildingLights)if(l)l.enabled=true;
        foreach(var mat in poweredSurfaces){mat.color=liveTints[mat];mat.EnableKeyword("_EMISSION");}
        stopCap.localPosition=StopPoint;
        red.mat.color=C(unlocked?"159F62":"FF3415");
        foreach(var src in GetComponentsInChildren<AudioSource>())
            if(src.clip==Sound("Ballast"))src.mute=false;
        powered=true;operating=starting=dragging=false;Capture(Application.isFocused);
        readerCanvas.gameObject.SetActive(true);
    }
    void UpdateLever(){
        if(!operating&&!powered)pull=MoveTowards(pull,0,Time.deltaTime*2);
        lever.localRotation=Quaternion.Euler(Lerp(54,-54,pull),0,0);
        leverView=MoveTowards(leverView,operating?1:0,Time.deltaTime*2.5f);
        if(leverView==0)return;
        float b=SmoothStep(0,1,leverView);
        // Sightline passes to the left of the shoulder, ahead of the chest.
        V eye=LeverCentre+new V(-.39f,.36f,-.72f);
        cam.transform.position=V.Lerp(player.transform.TransformPoint(V.up*1.64f),eye,b);
        cam.transform.rotation=Quaternion.Slerp(player.transform.rotation*Quaternion.Euler(pitch,0,0),
            Quaternion.LookRotation(LeverCentre+new V(0,-.07f,-.056f)-eye),b);
        cam.fieldOfView=Lerp(walkingFov,73f,b);
        cam.nearClipPlane=Lerp(walkingClip,.067f,b);
        kit.TouchReader(b,handle.position+new V(.052f,.024f,-.012f),true);
    }
}
