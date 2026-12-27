using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public sealed partial class FieldKit : MonoBehaviour
{
    public bool inspect;
    readonly Dictionary<string,Transform> bones=new();
    readonly List<Material> materials=new();
    readonly List<(Transform bone,Q rotation)> rest=new();
    readonly string[] fingers={"index","middle","ring","pinky"};
    Transform body,deck,lid;
    Renderer firstPersonSkin,fullSkin;
    readonly List<Renderer> headAccessories=new();
    void OnEnable(){
        RenderPipelineManager.beginCameraRendering+=SelectBody;
    }
    void OnDisable(){
        RenderPipelineManager.beginCameraRendering-=SelectBody;
    }
    // Choose per camera so Scene view and reflection cameras see the intact rig.
    void SelectBody(ScriptableRenderContext context,Camera view){
        if(!firstPersonSkin || !fullSkin || !bones.TryGetValue("head",out var head) || !head)return;
        V offset=view.transform.position-head.position;
        bool inside=view.transform.IsChildOf(transform) &&
            offset.sqrMagnitude<.32f*.32f && V.Dot(offset,transform.forward)>-.20f;
        firstPersonSkin.forceRenderingOff=!inside;
        var mode=inside?ShadowCastingMode.ShadowsOnly:ShadowCastingMode.On;
        fullSkin.shadowCastingMode=mode;
        foreach(var accessory in headAccessories)
            if(accessory)accessory.shadowCastingMode=mode;
    }
    V pelvisRest;
    CharacterController motor;
    public Transform Screen=>lid;
    public bool ScreenOpen=>opening>.15f;
    float stride=-.32f,motion,lift,tuck,opening,run;
    int movedFrame=-1;
    V travel;
    public float Sprint=>run;
    public float ContactSide {get;private set;}
    public float AdvanceGait(){
        movedFrame=Time.frameCount;
        V velocity=V.ProjectOnPlane(motor.velocity,V.up);
        float dt=Time.deltaTime,speed=motor.isGrounded?velocity.magnitude:0;
        float intensity=InverseLerp(2.7f,5,speed);
        run=MoveTowards(run,inspect?0:intensity,dt*4.5f);
        motion=MoveTowards(motion,Clamp01(speed/2.4f),dt*7);
        if(speed>.05f)travel=velocity.normalized;
        // One unit per footfall. Start a little before the first left heel strike.
        float before=stride;
        stride+=speed*dt/Lerp(1.07f,1.53f,intensity);
        ContactSide=FloorToInt(before)==FloorToInt(stride)?0:Repeat(stride,2)<1?-1:1;
        stride=Repeat(stride,2);
        return stride*PI;
    }
    public V HeadMotion(float phase){
        float gain=motion*(inspect?.22f:1);
        return new V(.016f*Sin(phase),-Lerp(.012f,.029f,run)*Cos(2*phase-.8f),0)*gain;
    }
    Material Mat(string hex,float gloss=.25f,Texture tex=null,bool glow=false){
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        Material m=new(Shader.Find("Universal Render Pipeline/Lit"));
        m.color=color;m.SetFloat("_Smoothness",gloss);
        if(tex)m.SetTexture("_BaseMap",tex);
        if(glow){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color);}
        materials.Add(m);return m;
    }
    public void Setup(GameObject model,Texture shirt,Texture pants,Texture shoes){
        motor=GetComponent<CharacterController>();
        body=Instantiate(model,transform,false).transform;
        if(body.TryGetComponent<Animator>(out var animator))animator.enabled=false;
        foreach(var t in body.GetComponentsInChildren<Transform>())bones[t.name]=t;
        // Align the source skeleton from its own foot direction.
        V toe=V.ProjectOnPlane(bones["ball_l"].position-bones["foot_l"].position+
            bones["ball_r"].position-bones["foot_r"].position,V.up);
        body.rotation=Q.FromToRotation(toe.normalized,transform.forward)*body.rotation;
        baseRotation=body.localRotation;
        pelvisRest=bones["pelvis"].localPosition;
        body.localPosition=new V(0,0,-.085f);

        var fabric=Mat("DADADA",.15f,shirt);
        var denim=Mat("CCCCCC",.13f,pants);
        var leather=Mat("CCCCCC",.32f,shoes);
        var skin=Mat("AA6747",.26f);
        var face=Mat("FFFFFF",.28f,Resources.Load<Texture2D>("Face"));
        var eyes=Mat("FFFFFF",.62f,Resources.Load<Texture2D>("Iris"));
        var frame=Mat("351E1A",.58f);
        var lens=Mat("E2F0FA",.92f);
        lens.color=new Color(.89f,.94f,.98f,.035f);
        lens.SetFloat("_Surface",1);
        lens.SetOverrideTag("RenderType","Transparent");
        lens.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        lens.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
        lens.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
        lens.SetInt("_ZWrite",0);
        lens.SetShaderPassEnabled("ShadowCaster",false);
        lens.SetShaderPassEnabled("DepthOnly",false);
        lens.SetShaderPassEnabled("DepthNormals",false);
        lens.renderQueue=(int)RenderQueue.Transparent;
        Material Masked(string texture,float cutoff){
            var m=Mat("392B28",.18f,Resources.Load<Texture2D>(texture));
            m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",cutoff);
            m.SetFloat("_Cull",0);m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue=(int)RenderQueue.AlphaTest;
            return m;
        }
        var hair=Masked("Strands",.24f);
        var brow=Masked("Brow",.20f);
        var graphite=Mat("24292E",.52f);
        foreach(var r in body.GetComponentsInChildren<Renderer>()){
            if(r.name=="Arjun_Lanyard")readerStrap=r;
            if(r.name=="Arjun_ID_Card")readerCard=r;
            if(r is SkinnedMeshRenderer sk)sk.updateWhenOffscreen=true;
            if(r.name=="Body3" && r is SkinnedMeshRenderer skinRenderer)
                AddBodyShadow(skinRenderer,face);
            if(r.name is "Hair" or "Arjun_Glasses" or "Eye" or "Eyebrows" or "Eyeleash"){
                headAccessories.Add(r);
                r.shadowCastingMode=ShadowCastingMode.On;
                r.enabled=true;
            }
            Material m=r.name switch {
                "Hair"=>hair,"Arjun_Glasses"=>frame,"Eye"=>eyes,"Eyebrows" or "Eyeleash"=>brow,
                "Arjun_Shirt_HalfSleeve"=>fabric,"Jeans"=>denim,"Shoes"=>leather,
                "Body3"=>skin,"Arjun_Smartwatch" or "Arjun_WristThread" or "Arjun_Lanyard" or "Arjun_ID_Card"=>graphite,
                _=>null
            };
            if(!m){r.enabled=false;continue;}
            var slots=r.sharedMaterials;
            for(int j=0;j<slots.Length;j++)slots[j]=m;
            // A null lens material renders magenta in the mirror.
            if(r.name=="Arjun_Glasses" && slots.Length>1)slots[1]=lens;
            r.sharedMaterials=slots;
        }
        foreach(var t in bones.Values)if(t!=body)rest.Add((t,t.localRotation));
        BuildLaptop(graphite);
    }
    void AddBodyShadow(SkinnedMeshRenderer visible,Material skin){
        // Share the animated skeleton. Only the camera mesh uses a tiny head.
        var shadow=new GameObject("Full body with head").AddComponent<SkinnedMeshRenderer>();
        shadow.transform.SetParent(visible.transform,false);
        shadow.sharedMesh=visible.sharedMesh;
        var slots=new Material[visible.sharedMesh.subMeshCount];
        for(int i=0;i<slots.Length;i++)slots[i]=skin;
        shadow.sharedMaterials=slots;
        for(int i=0;i<shadow.sharedMesh.blendShapeCount;i++){
            var shape=shadow.sharedMesh.GetBlendShapeName(i);
            if(shape.EndsWith("mouthSmileLeft") || shape.EndsWith("mouthSmileRight"))
                shadow.SetBlendShapeWeight(i,14f);
        }
        shadow.rootBone=visible.rootBone;
        shadow.bones=visible.bones;
        shadow.localBounds=visible.localBounds;
        shadow.updateWhenOffscreen=true;
        firstPersonSkin=visible;
        fullSkin=shadow;
        visible.forceRenderingOff=true;
        shadow.shadowCastingMode=ShadowCastingMode.On;
        visible.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var head=bones["head"];
        var cameraHead=Instantiate(head,head.parent,false);
        cameraHead.name="First person head";
        cameraHead.localScale=head.localScale*.001f;
        var palette=visible.bones;
        for(int i=0;i<palette.Length;i++){
            var bone=palette[i];
            if(!bone || !bone.IsChildOf(head))continue;
            var replacement=cameraHead;
            if(bone!=head){
                string path=bone.name;
                for(var parent=bone.parent;parent!=head;parent=parent.parent)
                    path=parent.name+"/"+path;
                replacement=cameraHead.Find(path);
            }
            if(replacement)palette[i]=replacement;
        }
        visible.bones=palette;
    }
    Transform Part(Transform parent,string label,V pos,V size,Material mat){
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var col=o.GetComponent<Collider>();col.enabled=false;Destroy(col);
        o.name=label;o.transform.SetParent(parent,false);o.transform.localPosition=pos;
        o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=mat;
        return o.transform;
    }
    Transform lampBand,lampButton,lampLens;
    Material lensLit,lensDark;
    Renderer lensRenderer;
    public void FitHeadlamp(){
        if(!bones.TryGetValue("head",out var head))return;
        // Measure the posed eye centres once, independent of FBX unit conversion.
        V eyes=transform.TransformPoint(0,1.73f,.025f);
        foreach(var r in headAccessories){
            if(r.name!="Eye" || !(r is SkinnedMeshRenderer sk))continue;
            var temp=new Mesh();
            sk.BakeMesh(temp);
            temp.RecalculateBounds();
            eyes=sk.transform.TransformPoint(temp.bounds.center);
            Destroy(temp);
        }
        lampBand=new GameObject("Headlamp / elastic strap").transform;
        lampBand.SetPositionAndRotation(eyes+transform.rotation*new V(0,.046f,-.074f),transform.rotation);
        lampBand.SetParent(head,true);
        var strap=Mat("232629",.12f);
        var bezel=Mat("50585A",.63f);
        var rubber=Mat("131718",.19f);
        var switchMat=Mat("DD7733",.28f);
        lensLit=Mat("FFF3D9",.85f,null,true);
        lensDark=Mat("51616A",.83f);
        Transform Mount(string label,V position,V size,Material mat,bool round=false){
            var t=Part(lampBand,label,position,size,mat);
            if(round){
                var cylinder=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                t.GetComponent<MeshFilter>().sharedMesh=cylinder.GetComponent<MeshFilter>().sharedMesh;
                cylinder.SetActive(false);Destroy(cylinder);
                t.localRotation=Q.Euler(90,0,0);
            }
            headAccessories.Add(t.GetComponent<Renderer>());
            return t;
        }
        V BandPoint(float a)=>new(.091f*Sin(a),.009f*(Cos(a)-1),.109f*Cos(a));
        for(int i=0;i<32;i++){
            V a=BandPoint(i*PI/16),b=BandPoint((i+1)*PI/16);
            Mount("Woven band",(a+b)*.5f,new(.005f,.026f,V.Distance(a,b)+.001f),strap).localRotation=Q.LookRotation(b-a,V.up);
        }
        Mount("Rear adjuster",new(0,-.018f,-.111f),new(.046f,.032f,.012f),rubber);
        Mount("Buckle",new(0,-.018f,-.118f),new(.006f,.03f,.004f),bezel);
        Mount("Lamp body",new(0,0,.116f),new(.079f,.036f,.027f),rubber);
        Mount("Reflector ring",new(0,0,.133f),new(.035f,.006f,.035f),bezel,true);
        lampLens=Mount("Lens",new(0,0,.14f),new(.026f,.0015f,.026f),lensDark,true);
        lensRenderer=lampLens.GetComponent<Renderer>();
        lampButton=Mount("Power switch",new(.041f,0,.118f),new(.008f,.014f,.016f),switchMat);
        // The visible lamp follows the skull. Keep the light ahead of the first-person
        // camera so the rig and strap cannot cast a permanent shadow across its beam.
    }
    public void HeadlampPose(Light beam,Transform view,float time){
        if(!lampBand)return;
        beam.transform.localRotation=Q.Euler(.85f,0,0);
        var lens=beam.enabled?lensLit:lensDark;
        if(lensRenderer.sharedMaterial!=lens)lensRenderer.sharedMaterial=lens;
        float push=SmoothStep(0,1,InverseLerp(.44f,.50f,time))*(1-SmoothStep(0,1,InverseLerp(.54f,.60f,time)));
        lampButton.localPosition=new(.041f-.003f*push,0,.118f);
        if(time<=0 || time>=1)return;
        // Lead with the elbow, then bring the index finger in from the temple.
        // Leave a short contact interval and ease the arm down more slowly.
        float phase=SmoothStep(0,1,InverseLerp(0,.46f,time))*
                    (1-SmoothStep(0,1,InverseLerp(.55f,1,time)));
        float press=SmoothStep(0,1,InverseLerp(.58f,1,phase));
        float curl=SmoothStep(0,1,InverseLerp(.05f,.65f,phase));
        Transform hand=bones["hand_r"],index=bones["index_01_r"];
        V home=hand.position;
        V forward=bones["middle_01_r"].position-home;
        V across=index.position-bones["pinky_01_r"].position;
        Q basis=Q.LookRotation(forward,V.Cross(forward,across));
        // Going through a forward-facing pose avoids an ambiguous half-turn from idle.
        Q low=Q.LookRotation(transform.forward-transform.up*.27f,-transform.right);
        Q high=Q.LookRotation(view.rotation*new V(-.21f,.95f,.21f),-view.right);
        Q touch=Q.LookRotation(lampBand.rotation*new V(-.53f,.76f,-.38f),-lampBand.right);
        Q orient=Q.Slerp(basis,low,SmoothStep(0,1,InverseLerp(0,.32f,phase)));
        orient=Q.Slerp(orient,high,SmoothStep(0,1,InverseLerp(.23f,.66f,phase)));
        orient=Q.Slerp(orient,touch,press);
        Q palm=orient*Q.Inverse(basis)*hand.rotation;
        hand.rotation=palm;
        V axis=orient*V.left;
        V pointing=orient*V.forward;
        // Bend in the hand's own plane, keeping the lengths of the phalanges.
        for(int i=0;i<fingers.Length;i++){
            string f=fingers[i];
            Transform a=bones[f+"_01_r"],b=bones[f+"_02_r"],c=bones[f+"_03_r"];
            float baseAngle=i==0?3:22+6*i;
            float jointAngle=i==0?7:45+6*i;
            V aim=Q.AngleAxis(baseAngle,axis)*pointing;
            aim=(aim+axis*((1.5f-i)*.034f)).normalized;
            a.rotation=Q.Slerp(Q.identity,Q.FromToRotation(b.position-a.position,aim),curl)*a.rotation;
            V bend=Q.AngleAxis(jointAngle,axis)*aim;
            b.rotation=Q.Slerp(Q.identity,Q.FromToRotation(c.position-b.position,bend),curl)*b.rotation;
            c.rotation=Q.AngleAxis((i==0?3:18+3*i)*curl,axis)*c.rotation;
        }
        var thumb=bones["thumb_01_r"];
        var thumbJoint=bones["thumb_02_r"];
        V thumbAim=orient*new V(-.46f,.64f,.62f);
        thumb.rotation=Q.Slerp(Q.identity,Q.FromToRotation(thumbJoint.position-thumb.position,thumbAim),curl)*thumb.rotation;
        thumbJoint.rotation=Q.AngleAxis(18*curl,axis)*thumbJoint.rotation;

        // Solve the wrist from the posed finger, instead of stretching the finger
        // towards a fixed point independently of its knuckles.
        var tip=bones["index_03_r"];
        V pad=tip.position+(tip.position-bones["index_02_r"].position).normalized*.017f;
        V contact=lampButton.position+lampBand.right*.006f;
        V atSwitch=home+contact-pad;
        V via=view.TransformPoint(.205f,-.115f,.315f);
        V wrist=V.Lerp(home,via,SmoothStep(0,1,InverseLerp(0,.62f,phase)));
        wrist=V.Lerp(wrist,atSwitch,press);
        wrist+=transform.right*(.065f*Sin(PI*phase));
        V pole=V.Lerp(transform.right-transform.up*1.6f,transform.right*.85f-transform.up+transform.forward*.38f,curl);
        Reach(bones["upperarm_r"],bones["lowerarm_r"],hand,wrist,pole);
        hand.rotation=palm;
    }
    void BuildLaptop(Material shell){
        deck=new GameObject("Field laptop").transform;deck.SetParent(transform,false);
        var rim=Mat("616A72",.68f);var key=Mat("11151B",.36f);
        var led=Mat("50DFB4",.4f,null,true);
        Part(deck,"Frame",V.zero,new(.36f,.016f,.228f),shell);
        Part(deck,"Edge",new(0,.008f,0),new(.356f,.002f,.224f),rim);
        Part(deck,"Keyboard",new(0,.01f,.035f),new(.326f,.002f,.115f),key);
        for(int row=0;row<6;row++)for(int col=0;col<16;col++){
            if(row==0 && col>4 && col<11)continue;
            bool space=row==0 && col==4;
            laptopKeys[row,col]=Part(deck,"Key",new(space?-.01f:(col-7.5f)*.02f,.012f,row*.0185f-.012f),
                new(space?.138f:.018f,.004f,.016f),shell);
        }
        Part(deck,"Trackpad",new(0,.0095f,-.067f),new(.116f,.001f,.068f),shell);
        Part(deck,"Power",new(.159f,.01f,-.09f),new(.01f,.002f,.002f),led);
        lid=new GameObject("Hinge").transform;lid.SetParent(deck,false);
        lid.localPosition=new(0,.023f,.108f);lid.localRotation=Q.Euler(-90,0,0);
        Part(lid,"Bezel",new(0,.106f,0),new(.359f,.212f,.008f),shell);
        Part(lid,"LCD",new(0,.106f,-.005f),new(.339f,.19f,.002f),Mat("09181D",.25f,null,true));
        Part(lid,"Webcam",new(0,.206f,-.005f),new(.006f,.004f,.002f),key);
        for(int s=-1;s<=1;s+=2){
            Part(deck,"Hinge barrel",new(.128f*s,.013f,.108f),new(.067f,.017f,.014f),shell);
            for(int j=0;j<7;j++)Part(deck,"Cooling vent",new(.18f*s,0,.014f*j-.019f),new(.002f,.004f,.008f),key);
        }
    }
    // Two-link solve with elbows pointing down and out.
    static void Reach(Transform upper,Transform elbow,Transform wrist,V goal,V pole){
        V ray=goal-upper.position;
        float a=V.Distance(upper.position,elbow.position),b=V.Distance(elbow.position,wrist.position);
        float d=Clamp(ray.magnitude,Abs(a-b)+.001f,a+b-.001f);
        float x=(a*a+d*d-b*b)/(2*d);
        V joint=ray.normalized*x+V.ProjectOnPlane(pole,ray).normalized*Sqrt(Max(0,a*a-x*x));
        upper.rotation=Q.FromToRotation(elbow.position-upper.position,joint)*upper.rotation;
        elbow.rotation=Q.FromToRotation(wrist.position-elbow.position,goal-elbow.position)*elbow.rotation;
    }
    void Grip(int side,string suffix,float support,float sway){
        Transform hand=bones["hand"+suffix];
        V target=deck.TransformPoint(side*.183f,-.05f,-.057f);
        if(side>0){
            V relaxed=transform.TransformPoint(.29f,.923f+.035f*Abs(sway),-.045f+.15f*sway);
            // Pump the free arm across the chest on the opposite leg's strike.
            V pump=transform.TransformPoint(.235f-.069f*sway,1.29f+.16f*sway,.155f+.257f*sway);
            relaxed=V.Lerp(relaxed,pump,run);
            target=V.Lerp(relaxed,target,support)+transform.forward*(.09f*Sin(PI*support));
        }
        Reach(bones["upperarm"+suffix],bones["lowerarm"+suffix],hand,
            target,transform.right*side-V.up*1.6f);
        V forward=bones["middle_01"+suffix].position-hand.position;
        V across=(bones["index_01"+suffix].position-bones["pinky_01"+suffix].position)*side;
        Q basis=Q.LookRotation(forward,V.Cross(forward,across));
        Q grip=deck.rotation*Q.Euler(-9,-side*32,0);
        Q relaxedPalm=transform.rotation*Q.LookRotation(new V(0,-1,.15f),V.left);
        relaxedPalm=Q.Slerp(relaxedPalm,transform.rotation*Q.LookRotation(new V(-.28f,.22f,1),V.left),run);
        hand.rotation=Q.Slerp(relaxedPalm,grip,support)*Q.Inverse(basis)*hand.rotation;
        foreach(string finger in fingers){
            Transform a=bones[finger+"_01"+suffix],b=bones[finger+"_02"+suffix];
            V dir=deck.TransformDirection(-side*.85f,.04f,.52f);
            dir=V.Slerp(transform.TransformDirection(V.Lerp(new V(-.38f,-1,.12f),new V(-.55f,.06f,.8f),run)),dir,support);
            a.rotation=Q.FromToRotation(b.position-a.position,dir)*a.rotation;
            b.rotation=Q.AngleAxis(Lerp(32,64,run)*(1-support),-transform.forward)*b.rotation;
        }
        Transform thumb=bones["thumb_01"+suffix],mid=bones["thumb_02"+suffix],tip=bones["thumb_03"+suffix];
        if(support<=0)return;
        Q thumbRest=thumb.localRotation,midRest=mid.localRotation,tipRest=tip.localRotation;
        Reach(thumb,mid,tip,deck.TransformPoint(side*.175f,Lerp(.031f,.016f,opening),.016f),side*deck.right);
        tip.rotation=Q.FromToRotation(tip.position-mid.position,deck.forward-side*deck.right)*tip.rotation;
        thumb.localRotation=Q.Slerp(thumbRest,thumb.localRotation,support);
        mid.localRotation=Q.Slerp(midRest,mid.localRotation,support);
        tip.localRotation=Q.Slerp(tipRest,tip.localRotation,support);
    }
    public void LeanToRead(float amount,float pitch){
        if(!deck)return;
        var spine=bones["spine_01"];
        spine.rotation=Q.AngleAxis(31f*amount,transform.right)*spine.rotation;
        var head=bones["head"];
        head.rotation=Q.Slerp(head.rotation,Q.AngleAxis(32f-Clamp(pitch*.55f,-35,45),transform.right)*head.rotation,amount);
    }
    public void Pose(float pitch,bool panel,bool near,bool unlocked){
        if(!deck)return;
        foreach(var pair in rest)pair.bone.localRotation=pair.rotation;
        // Restore translation as well as rotation before each procedural pose.
        body.localRotation=baseRotation;
        bones["pelvis"].localPosition=pelvisRest;
        bones["head"].rotation=Q.AngleAxis(Clamp(pitch*.55f,-35,45),transform.right)*bones["head"].rotation;
        float dt=Time.deltaTime;
        if(movedFrame!=Time.frameCount){
            motion=MoveTowards(motion,0,dt*8);
            run=MoveTowards(run,0,dt*6);
            ContactSide=0;
        }
        // One reversible timeline. The lid stays shut until both hands arrive.
        lift=MoveTowards(lift,inspect&&!panel?1:0,dt/1.05f);
        float raise=SmoothStep(0,1,InverseLerp(0,.59f,lift));
        float support=SmoothStep(0,1,InverseLerp(.24f,.61f,lift));
        opening=SmoothStep(0,1,InverseLerp(.61f,1,lift));
        bool close=Physics.SphereCast(transform.position+V.up*1.3f,.16f,transform.forward,out _,.57f);
        tuck=MoveTowards(tuck,close?1:0,dt*5);
        float phase=stride*PI;
        float sway=Cos(phase-.26f)*motion;
        float bounce=-Cos(2*phase-.8f)*motion;
        body.localPosition=new(.02f*Sin(phase)*motion,Lerp(.011f,.028f,run)*bounce-.035f*run,-.085f);
        var chest=bones["spine_01"];
        chest.rotation=Q.AngleAxis(9*run,transform.right)*Q.AngleAxis(-7*sway*run,V.up)*chest.rotation;
        // Rotate around the carrying wrist so the case never leaves the left hand.
        V carry=new(-.35f,.966f+.012f*Abs(sway),.04f-.064f*sway);
        carry+=run*new V(-.02f,.116f-.039f*sway,.085f-.085f*sway);
        Q raised=Q.Euler(-4,0,sway*2);
        V display=new(.015f*sway,1.42f+.006f*Sin(Time.time*2)+.012f*Abs(sway),.386f-.145f*tuck);
        V anchor=new(-.183f,-.05f,-.057f);
        V wrist=V.Lerp(carry,display+raised*anchor,raise);
        wrist.z+=.05f*Sin(PI*raise);
        deck.localRotation=Q.Slerp(Q.Euler((4+8*run)*sway,0,-90),raised,raise);
        deck.localPosition=wrist-deck.localRotation*anchor;
        lid.localRotation=Q.Euler(Lerp(-90,23,opening),0,0);
        for(int side=-1;side<=1;side+=2){
            string suffix=side<0?"_l":"_r";
            Transform thigh=bones["thigh"+suffix],calf=bones["calf"+suffix],foot=bones["foot"+suffix];
            Q flat=foot.rotation;
            if(motion>0){
                float cycle=Repeat(stride+(side>0?1:0),2);
                float planted=Lerp(.96f,.68f,run);
                float recovery=InverseLerp(planted,2,cycle);
                float swing=Sin(PI*recovery);
                float reach=Lerp(.26f,.36f,run);
                float offset=cycle<planted?Lerp(reach,-reach,cycle/planted):SmoothStep(-reach,reach,recovery);
                V goal=foot.position+motion*(travel*offset+V.up*(swing*Lerp(.10f,.26f,run)-.011f*bounce));
                Reach(thigh,calf,foot,goal,transform.forward+side*.09f*transform.right);
                foot.rotation=Q.AngleAxis(swing*motion*Lerp(13,39,run)*(1-recovery),transform.right)*flat;
            }
            Grip(side,suffix,side<0?1:support,sway);
        }
    }
    bool hatchStowed;
    public void KneelAtHatch(V floor,float bend,float grip,float tug){
        if(!deck)return;
        hatchStowed=bend>=.06f;
        deck.gameObject.SetActive(!hatchStowed);
        body.position=V.Lerp(body.position,floor+new V(0,0,-1.49f),bend);
        body.rotation=Q.Slerp(body.rotation,baseRotation,bend);
        var pelvis=bones["pelvis"];
        pelvis.position=V.Lerp(pelvis.position,floor+new V(0,.445f,-1.49f),bend);
        var spine=bones["spine_01"];
        spine.rotation=Q.AngleAxis(52*bend-5*tug,V.right)*spine.rotation;
        for(int side=-1;side<=1;side+=2){
            string suffix=side<0?"_l":"_r";
            var foot=bones["foot"+suffix];
            var ankle=foot.rotation;
            V plant=side<0?new V(-.245f,.09f,-1.23f):new V(.16f,.115f,-1.87f);
            Reach(bones["thigh"+suffix],bones["calf"+suffix],foot,
                V.Lerp(foot.position,floor+plant,bend),V.forward+V.right*(side*.36f));
            foot.rotation=Q.AngleAxis(side>0?72*bend:0,V.right)*ankle;
            if(grip<=0)continue;
            var hand=bones["hand"+suffix];
            V forward=bones["middle_01"+suffix].position-hand.position;
            V across=(bones["index_01"+suffix].position-bones["pinky_01"+suffix].position)*side;
            Q basis=Q.LookRotation(forward,V.Cross(forward,across));
            Q turn=Q.LookRotation(new V(-.12f*side,-.24f,1),V.down)*Q.Inverse(basis);
            Q palm=Q.Slerp(hand.rotation,turn*hand.rotation,grip);
            V knuckle=floor+new V(side*.083f,.252f,-.665f);
            V wrist=knuckle-turn*forward;
            V target=V.Lerp(hand.position,wrist,grip)+V.up*(.11f*Sin(PI*grip));
            Reach(bones["upperarm"+suffix],bones["lowerarm"+suffix],hand,target,V.right*side-V.up*.5f);
            hand.rotation=palm;
            foreach(string finger in fingers){
                Transform a=bones[finger+"_01"+suffix],b=bones[finger+"_02"+suffix],c=bones[finger+"_03"+suffix];
                V curl=new V(a.position.x,floor.y+.193f,floor.z-.673f);
                Reach(a,b,c,V.Lerp(c.position,curl,grip),V.forward);
                c.rotation=Q.Slerp(c.rotation,Q.FromToRotation(c.position-b.position,V.back)*c.rotation,grip);
            }
            var thumb=bones["thumb_01"+suffix];
            var joint=bones["thumb_02"+suffix];
            V dir=new V(-side*.36f,-.55f,1);
            thumb.rotation=Q.Slerp(thumb.rotation,Q.FromToRotation(joint.position-thumb.position,dir)*thumb.rotation,grip);
        }
    }
    void OnDestroy(){foreach(var m in materials)Destroy(m);}
}
