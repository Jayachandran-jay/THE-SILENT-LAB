using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    readonly Transform[,] deskKeys=new Transform[5,16];
    void DeskKey(int row,int col,float x,float z){
        var key=GameObject.CreatePrimitive(PrimitiveType.Cube);
        key.name="Keycap";
        key.GetComponent<BoxCollider>().enabled=false;
        key.GetComponent<MeshRenderer>().sharedMaterial=steel.mat;
        key.transform.SetParent(transform,false);
        key.transform.localPosition=new(x+(col-7.5f)*.031f,1.54f,z-.27f+row*.03f);
        key.transform.localScale=new(.026f,.013f,.025f);
        deskKeys[row,col]=key.transform;
    }
}

public sealed partial class FieldKit
{
    readonly Transform[,] laptopKeys=new Transform[6,16];
    [System.NonSerialized] public Transform[,] workstationKeys;
    Q baseRotation;
    Transform pressed;
    float homeHeight;
    int row=2,col=7;
    float strokeAt=-10;
    V leftAim,rightAim;
    static readonly string[] rows={" ","  zxcvbnm,./","  asdfghjkl;'"," qwertyuiop[]"," 1234567890-="};
    public void KeyLegends(Font font){
        void Labels(Transform[,] board,bool desk){
            var first=board[0,0];
            if(!first)return;
            var plane=new GameObject("Key legends",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            plane.renderMode=RenderMode.WorldSpace;
            var rect=(RectTransform)plane.transform;
            rect.SetParent(first.parent,false);
            rect.localPosition=first.localPosition+V.up*(desk?.0068f:.0023f);
            rect.localRotation=Q.Euler(90,0,0);
            rect.localScale=V.one*(desk?.031f:.02f)/64;
            rect.sizeDelta=new Vector2(2048,768);
            for(int r=1;r<=4;r++){
                string text=rows[r].ToUpperInvariant().PadRight(13);
                text+=r==2?"ENT":r==4?"DEL":"";
                var line=new GameObject("Lettering",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
                line.rectTransform.SetParent(rect,false);
                line.rectTransform.sizeDelta=new Vector2(1060,60);
                line.rectTransform.anchoredPosition=new Vector2(498,r*64*(desk?.03f/.031f:.0185f/.02f));
                line.font=font;line.fontSize=21;line.color=new Color(.84f,.86f,.83f);
                line.alignment=TextAnchor.MiddleLeft;line.raycastTarget=false;
                line.text=string.Join("    ",text.ToCharArray());
            }
        }
        Labels(workstationKeys,true);
        if(deck)Labels(laptopKeys,false);
    }
    public void ClearStroke(){
        if(pressed){
            V p=pressed.localPosition;p.y=homeHeight;pressed.localPosition=p;
        }
        pressed=null;
        strokeAt=-10;
    }
    public void Stroke(char c){
        ClearStroke();
        c=char.ToLowerInvariant(c);
        row=2;col=13;
        if(c==' '){row=0;col=4;}
        else if(c=='\b'){row=4;col=13;}
        else if(c=='^'){row=1;col=14;}
        else for(int i=1;i<rows.Length;i++){
            int k=rows[i].IndexOf(c);
            if(k>=0){row=i;col=k;break;}
        }
        strokeAt=Time.unscaledTime;
    }
    public void TypePose(float desk,float lap){
        if(!deck)return;
        deck.gameObject.SetActive(desk<.45f && !hatchStowed);
        if(desk<=0 && lap<=0){leftAim=rightAim=V.zero;return;}
        bool atDesk=desk>lap;
        if(atDesk){
            body.position=V.Lerp(body.position,new V(-1.06f,.72f,41.50f),desk);
            body.rotation=Q.Slerp(body.rotation,baseRotation,desk);
            var pelvis=bones["pelvis"];
            pelvis.position=pelvis.parent.TransformPoint(pelvisRest)-V.up*(.22f*desk);
            var spine=bones["spine_01"];
            spine.rotation=Q.AngleAxis(22*desk,V.right)*spine.rotation;
            for(int s=-1;s<=1;s+=2){
                string suffix=s<0?"_l":"_r";
                var foot=bones["foot"+suffix];
                Q straight=foot.rotation;
                Reach(bones["thigh"+suffix],bones["calf"+suffix],foot,
                    V.Lerp(foot.position,new V(-1.06f+s*.16f,.802f,41.66f),desk),V.forward);
                foot.rotation=straight;
            }
        }
        var keys=atDesk?workstationKeys:laptopKeys;
        var key=keys[row,col];
        float age=Time.unscaledTime-strokeAt;
        float down=SmoothStep(0,1,InverseLerp(.025f,.072f,age))*(1-SmoothStep(0,1,InverseLerp(.09f,.155f,age)));
        if(age<.16f&&key&&!pressed){pressed=key;homeHeight=key.localPosition.y;}
        if(pressed){
            V p=pressed.localPosition;p.y=homeHeight-down*(atDesk?.006f:.002f);
            pressed.localPosition=p;
            if(age>.16f)pressed=null;
        }
        int activeSide=atDesk&&col<7?-1:1;
        // Return to the home row after the last key instead of holding the reach.
        float settle=SmoothStep(0,1,InverseLerp(.20f,.49f,age));
        for(int s=atDesk?-1:1;s<=1;s+=2){
            var restKey=keys[2,s<0?5:8];
            bool active=s==activeSide;
            var target=active?key:restKey;
            if(!target)continue;
            V aim=V.Lerp(target.position,restKey.position,settle)
                +target.up*(target.localScale.y*.5f+.006f+(1-(active?down:0))*.021f
                +.002f*Sin(Time.time*3.2f+s)*settle);
            ref V current=ref (s<0?ref leftAim:ref rightAim);
            if(current==V.zero)current=aim;
            current=V.MoveTowards(current,aim,Time.unscaledDeltaTime*6.8f);
            int finger=0;
            if(atDesk&&active&&age<.2f&&row!=0)
                finger=Clamp(s<0?5-col:col-8,0,3);
            TypeHand(s,current,atDesk?desk:lap,atDesk?V.forward:deck.forward,atDesk?V.up:deck.up,fingers[finger]);
        }
    }
    void TypeHand(int side,V contact,float blend,V forward,V up,string striking){
        string suffix=side<0?"_l":"_r";
        Transform hand=bones["hand"+suffix],upper=bones["upperarm"+suffix],elbow=bones["lowerarm"+suffix];
        V right=V.Cross(up,forward);
        V dir=(forward*.88f-right*side*.47f).normalized;
        V knuckle=bones[striking+"_01"+suffix].position-hand.position;
        V axis=bones["middle_01"+suffix].position-hand.position;
        V across=(bones["index_01"+suffix].position-bones["pinky_01"+suffix].position)*side;
        Q orient=Q.LookRotation(dir,-up)*Q.Inverse(Q.LookRotation(axis,V.Cross(axis,across)));
        Q palm=Q.Slerp(hand.rotation,orient*hand.rotation,blend);
        V wrist=contact-orient*knuckle-dir*.051f+up*.058f;
        Reach(upper,elbow,hand,V.Lerp(hand.position,wrist,blend),right*side-up*1.25f);
        hand.rotation=palm;
        foreach(string finger in fingers){
            Transform a=bones[finger+"_01"+suffix],b=bones[finger+"_02"+suffix],c=bones[finger+"_03"+suffix];
            V tipDir=(dir*.62f-up*.78f).normalized;
            float reach=finger=="pinky"?.013f:.018f;
            V end=finger==striking?contact-tipDir*reach:a.position+dir*.039f-up*.023f;
            Reach(a,b,c,V.Lerp(c.position,end,blend),up);
            c.rotation=Q.Slerp(c.rotation,Q.FromToRotation(c.position-b.position,tipDir)*c.rotation,blend);
        }
    }
}
