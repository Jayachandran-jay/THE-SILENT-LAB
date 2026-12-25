using UnityEngine;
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
    V pelvisRest;
    CharacterController motor;
    public Transform Screen=>lid;
    public bool ScreenOpen=>opening>.15f;
    float stride,motion,lift,tuck,opening;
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
        var graphite=Mat("24292E",.52f);
        foreach(var r in body.GetComponentsInChildren<Renderer>()){
            if(r.name=="Arjun_Lanyard")readerStrap=r;
            if(r.name=="Arjun_ID_Card")readerCard=r;
            if(r is SkinnedMeshRenderer sk)sk.updateWhenOffscreen=true;
            if(r.name=="Body3" && r is SkinnedMeshRenderer skinRenderer)
                AddBodyShadow(skinRenderer,skin);
            if(r.name=="Hair" || r.name=="Arjun_Glasses"){
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                r.enabled=true;
            }
            Material m=r.name switch {
                "Hair" or "Arjun_Glasses"=>graphite,
                "Arjun_Shirt_HalfSleeve"=>fabric,"Jeans"=>denim,"Shoes"=>leather,
                "Body3"=>skin,"Arjun_Smartwatch" or "Arjun_WristThread" or "Arjun_Lanyard" or "Arjun_ID_Card"=>graphite,
                _=>null
            };
            if(!m){r.enabled=false;continue;}
            var slots=r.sharedMaterials;
            for(int j=0;j<slots.Length;j++)slots[j]=m;
            r.sharedMaterials=slots;
        }
        foreach(var t in bones.Values)if(t!=body)rest.Add((t,t.localRotation));
        BuildLaptop(graphite);
    }
    void AddBodyShadow(SkinnedMeshRenderer visible,Material skin){
        // Share the animated skeleton. Only the camera mesh uses a tiny head.
        var shadow=new GameObject("Full body shadow").AddComponent<SkinnedMeshRenderer>();
        shadow.transform.SetParent(visible.transform,false);
        shadow.sharedMesh=visible.sharedMesh;
        var slots=new Material[visible.sharedMesh.subMeshCount];
        for(int i=0;i<slots.Length;i++)slots[i]=skin;
        shadow.sharedMaterials=slots;
        shadow.rootBone=visible.rootBone;
        shadow.bones=visible.bones;
        shadow.localBounds=visible.localBounds;
        shadow.updateWhenOffscreen=true;
        shadow.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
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
            target=V.Lerp(relaxed,target,support)+transform.forward*(.09f*Sin(PI*support));
        }
        Reach(bones["upperarm"+suffix],bones["lowerarm"+suffix],hand,
            target,transform.right*side-V.up*1.6f);
        V forward=bones["middle_01"+suffix].position-hand.position;
        V across=(bones["index_01"+suffix].position-bones["pinky_01"+suffix].position)*side;
        Q basis=Q.LookRotation(forward,V.Cross(forward,across));
        Q grip=deck.rotation*Q.Euler(-9,-side*32,0);
        Q relaxedPalm=transform.rotation*Q.LookRotation(new V(0,-1,.15f),V.left);
        hand.rotation=Q.Slerp(relaxedPalm,grip,support)*Q.Inverse(basis)*hand.rotation;
        foreach(string finger in fingers){
            Transform a=bones[finger+"_01"+suffix],b=bones[finger+"_02"+suffix];
            V dir=deck.TransformDirection(-side*.85f,.04f,.52f);
            dir=V.Slerp(transform.TransformDirection(-.38f,-1,.12f),dir,support);
            a.rotation=Q.FromToRotation(b.position-a.position,dir)*a.rotation;
            b.rotation=Q.AngleAxis(32*(1-support),-transform.forward)*b.rotation;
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
        V velocity=V.ProjectOnPlane(motor.velocity,V.up);
        float dt=Time.deltaTime,speed=velocity.magnitude;
        stride+=speed*dt*3.3f;
        motion=MoveTowards(motion,Clamp01(speed/2.6f),dt*6);
        // One reversible timeline. The lid stays shut until both hands arrive.
        lift=MoveTowards(lift,inspect&&!panel?1:0,dt/1.05f);
        float raise=SmoothStep(0,1,InverseLerp(0,.59f,lift));
        float support=SmoothStep(0,1,InverseLerp(.24f,.61f,lift));
        opening=SmoothStep(0,1,InverseLerp(.61f,1,lift));
        bool close=Physics.SphereCast(transform.position+V.up*1.3f,.16f,transform.forward,out _,.57f);
        tuck=MoveTowards(tuck,close?1:0,dt*5);
        float sway=Sin(stride)*motion;
        body.localPosition=new(.016f*sway,.016f*Abs(sway),-.085f);
        // Rotate around the carrying wrist so the case never leaves the left hand.
        V carry=new(-.35f,.966f+.012f*Abs(sway),.04f-.064f*sway);
        Q raised=Q.Euler(-4,0,sway*2);
        V display=new(.015f*sway,1.42f+.006f*Sin(Time.time*2)+.012f*Abs(sway),.386f-.145f*tuck);
        V anchor=new(-.183f,-.05f,-.057f);
        V wrist=V.Lerp(carry,display+raised*anchor,raise);
        wrist.z+=.05f*Sin(PI*raise);
        deck.localRotation=Q.Slerp(Q.Euler(4*sway,0,-90),raised,raise);
        deck.localPosition=wrist-deck.localRotation*anchor;
        lid.localRotation=Q.Euler(Lerp(-90,23,opening),0,0);
        for(int side=-1;side<=1;side+=2){
            string suffix=side<0?"_l":"_r";
            Transform thigh=bones["thigh"+suffix],calf=bones["calf"+suffix],foot=bones["foot"+suffix];
            Q flat=foot.rotation;
            V axis=V.Cross(V.up,speed>.05f?velocity.normalized:transform.forward);
            thigh.rotation=Q.AngleAxis(side*sway*26,axis)*thigh.rotation;
            calf.rotation=Q.AngleAxis(Max(0,-side*Cos(stride))*motion*32,transform.right)*calf.rotation;
            foot.rotation=flat;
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
