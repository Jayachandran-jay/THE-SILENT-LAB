using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    readonly Dictionary<string,Image> pads=new();
    Text readout,feedback,linkLine,copyLabel;
    float readerZoom,tapTime=-10;
    string touched;
    V tip;
    static readonly V readerEye=new(1.94f,2.18f,18.10f);

    void BuildReader(){
        var canvas=new GameObject("AC-03 glass",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
        readerCanvas=canvas;
        canvas.renderMode=RenderMode.WorldSpace;
        var screen=(RectTransform)canvas.transform;
        screen.SetParent(transform,false);
        screen.localPosition=new(2,2.14f,18.633f);
        screen.localScale=V.one*.0005f;
        screen.sizeDelta=new Vector2(1400,800);
        var font=Resources.Load<Font>("DejaVuSansMono");
        Text Print(Transform holder,string value,float y,int size,string color,float width=854){
            var label=new GameObject("LCD",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            label.rectTransform.SetParent(holder,false);
            label.rectTransform.sizeDelta=new Vector2(width,84);
            label.rectTransform.anchoredPosition=new Vector2(0,y);
            label.font=font;label.fontSize=size;label.alignment=TextAnchor.MiddleCenter;
            label.raycastTarget=false;label.supportRichText=false;
            label.text=value;label.color=C(color);
            return label;
        }
        readerMask=new Texture2D(40,40,TextureFormat.RGBA32,false);
        for(int y=0;y<40;y++)for(int x=0;x<40;x++){
            var d=new Vector2(Max(0,Abs(x-19.5f)-2),Max(0,Abs(y-19.5f)-2));
            readerMask.SetPixel(x,y,new Color(1,1,1,Clamp01(18-d.magnitude)));
        }
        readerMask.wrapMode=TextureWrapMode.Clamp;
        readerMask.Apply();
        readerShape=Sprite.Create(readerMask,new Rect(0,0,40,40),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(19,19,19,19));
        Image Box(string id,float x,float y,float w,float h,string color){
            var cap=new GameObject(id,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            cap.rectTransform.SetParent(screen,false);
            cap.rectTransform.sizeDelta=new Vector2(w,h);
            cap.rectTransform.anchoredPosition=new Vector2(x,y);
            cap.sprite=readerShape;cap.type=Image.Type.Sliced;
            cap.color=C(color);cap.raycastTarget=false;
            return cap;
        }
        Box("Glass",0,0,1400,800,"102024");
        var status=Box("Office",-333,40,664,490,"071417");
        Print(status.transform,"A A R A N Y A   /   AC-03",181,33,"A0E2C4");
        readerDisplay=Print(status.transform,"MAIN OFFICE  /  LOCKED",84,29,"FFB776");
        readout=Print(status.transform,"",-5,52,"E1FFF1");
        feedback=Print(status.transform,"",-125,27,"ADC3C0",630);
        feedback.resizeTextForBestFit=true;feedback.resizeTextMinSize=16;feedback.resizeTextMaxSize=27;
        Box("Address rim",0,338,1330,84,"40575A");
        selection=Box("Address bar",0,338,1324,78,"183235");
        linkLine=Print(selection.transform,Site,0,35,"DCF0EA",1230);
        linkLine.alignment=TextAnchor.MiddleLeft;
        var hint=Print(screen,"E  /  ESC     CLOSE",-306,26,"98B3B2",580);
        hint.rectTransform.anchoredPosition=new Vector2(348,-306);
        for(int i=0;i<Keys.Length;i++){
            string id=Keys[i];
            float x=350+(i%3-1)*216,y=231-i/3*128;
            Box("Rim",x,y,205,114,"40575A");
            var key=Box(id,x,y,201,110,"20373D");
            pads.Add(id,key);
            Print(key.transform,id,0,id.Length==1?48:32,id=="ENTER"?"0C3029":"DCF0EA",195);
        }
        copyLabel=Print(screen,"",-306,24,"9DDDC6",634);
        copyLabel.rectTransform.anchoredPosition=new Vector2(-333,-306);
    }
    Sprite readerShape;
    Texture2D readerMask;
    Image selection;
    bool dragLink;
    float linkStart;
    bool DragLink(){
        var mouse=Mouse.current;
        var area=selection.rectTransform;
        Vector2 pos=mouse.position.ReadValue();
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(area,pos,cam,out var local))return false;
        if(mouse.leftButton.wasPressedThisFrame&&area.rect.Contains(local)){
            linkStart=local.x;dragLink=true;
        }
        if(!dragLink)return false;
        if(!mouse.leftButton.isPressed){
            dragLink=false;
            if(Abs(local.x-linkStart)>area.rect.width*.13f&&Abs(local.y)<85)CopyGameLink();
        }
        return true;
    }
    string HitReader(){
        Vector2 mouse=Mouse.current.position.ReadValue();
        foreach(var pad in pads)
            if(RectTransformUtility.RectangleContainsScreenPoint(pad.Value.rectTransform,mouse,cam))return pad.Key;
        return null;
    }
    void Touch(string key){
        touched=key;
        tapTime=Time.unscaledTime;
    }
    void UpdateReader(){
        if(!powered)return;
        readerZoom=MoveTowards(readerZoom,panel?1:0,Time.unscaledDeltaTime*2.35f);
        float blend=SmoothStep(0,1,readerZoom);
        float age=Time.unscaledTime-tapTime;
        string hover=panel&&readerZoom>.95f&&Mouse.current!=null?HitReader():null;
        foreach(var pad in pads){
            bool flash=pad.Key==touched&&age<.21f;
            pad.Value.color=C(flash?"53C3AB":pad.Key=="ENTER"?"A2DEC5":hover==pad.Key?"385A60":"20373D");
        }
        readout.text=unlocked?"OPEN":new string('*',digits.Length).PadRight(4,'_').Insert(3,"  ").Insert(2,"  ").Insert(1,"  ");
        feedback.text=unlocked?"Welcome":checking?"Verifying…":!panel?"MAIN OFFICE":notice==""?"Enter access code":notice;
        selection.color=C(dragLink?"346E70":"183235");
        copyLabel.text=Time.unscaledTime<copiedUntil?"Session link copied":
            dragLink?"Release to copy":pairing==null?"Drag across URL to copy":syncState;
        kit.SetReaderBadgeHidden(blend>0);
        readerLight.intensity=Lerp(.58f,.12f,blend);
        if(blend==0){tip=V.zero;return;}
        var home=player.transform.TransformPoint(V.up*(1.64f+.018f*Sin(step)));
        cam.transform.position=V.Lerp(home,readerEye,blend);
        cam.transform.rotation=Q.Slerp(player.transform.rotation*Q.Euler(pitch,0,0),Q.LookRotation(new V(2,2.14f,18.633f)-readerEye),blend);
        // Allow room for the housing and the approaching wrist on narrow screens.
        float fit=2*Rad2Deg*Atan(Max(.55f,.85f/cam.aspect));
        cam.fieldOfView=Lerp(walkingFov,fit,blend);
        cam.nearClipPlane=Lerp(walkingClip,.075f,SmoothStep(0,1,Clamp01(blend*2)));
        bool tap=age<.32f && touched!=null;
        string target=tap?touched:dragLink?null:hover;
        V aim=target==null?new V(2.32f,1.89f,18.54f):pads[target].transform.position;
        float depth=tap?SmoothStep(0,1,InverseLerp(.02f,.11f,age))*(1-SmoothStep(0,1,InverseLerp(.16f,.31f,age))):0;
        aim.z=18.552f+.073f*depth;
        if(tip==V.zero)tip=aim;
        tip=V.MoveTowards(tip,aim,Time.unscaledDeltaTime*5.4f);
        kit.TouchReader(blend,tip);
    }
}

public sealed partial class FieldKit
{
    Renderer readerStrap,readerCard;
    public void SetReaderBadgeHidden(bool hidden){
        if(readerStrap)readerStrap.forceRenderingOff=hidden;
        if(readerCard)readerCard.forceRenderingOff=hidden;
    }
    public void TouchReader(float blend,V tip,bool pulling=false,bool stopping=false){
        if(!deck)return;
        V oldPosition=body.position;
        Q oldRotation=body.rotation;
        body.position=V.Lerp(oldPosition,stopping?new V(tip.x-.24f,0,13.97f):pulling?new V(tip.x-.205f,.02f,13.79f):new V(1.94f,.72f,17.97f),blend);
        body.rotation=Q.Slerp(oldRotation,baseRotation,blend);
        // Follow low targets with a small shoulder lean.
        var spine=bones["spine_01"];
        V grip=bones["hand_l"].position;
        spine.rotation=Q.AngleAxis(stopping?11f*blend:8f*blend*InverseLerp(2.17f,1.86f,tip.y+(pulling?.72f:0)),V.right)*spine.rotation;
        // Keep the carried laptop rigidly aligned to the left hand during the lean.
        Q turn=body.rotation*Q.Inverse(oldRotation);
        deck.position=body.position+turn*(deck.position-oldPosition)+bones["hand_l"].position-grip;
        deck.rotation=turn*deck.rotation;
        Transform hand=bones["hand_r"];
        V axis=bones["middle_01_r"].position-hand.position;
        V across=bones["index_01_r"].position-bones["pinky_01_r"].position;
        V point=stopping?new V(-.17f,-.14f,.97f).normalized:pulling?new V(-.3f,.12f,.95f).normalized:new V(-.35f,.51f,.79f).normalized;
        Q turnPalm=Q.LookRotation(point,stopping?V.up:pulling?V.down:V.forward)*Q.Inverse(Q.LookRotation(axis,V.Cross(axis,across)));
        Q palm=Q.Slerp(hand.rotation,turnPalm*hand.rotation,blend);
        V wrist=tip-turnPalm*(bones["index_01_r"].position-hand.position)-point*.079f;
        if(pulling){
            // Centre the palm over the bar while the fingers curl around its front.
            wrist=tip-turnPalm*axis-V.forward*.025f+V.up*.025f;
        }
        Reach(bones["upperarm_r"],bones["lowerarm_r"],hand,V.Lerp(hand.position,wrist,blend),V.right-V.up);
        hand.rotation=palm;
        foreach(string finger in fingers){
            Transform a=bones[finger+"_01_r"],b=bones[finger+"_02_r"],c=bones[finger+"_03_r"];
            bool index=finger=="index";
            V end=pulling?a.position+V.forward*.043f+V.down*.027f:index?tip-point*.018f:a.position+V.forward*.036f+V.down*.012f;
            Reach(a,b,c,V.Lerp(c.position,end,blend),V.up);
            V dir=index&&!pulling?point:V.down;
            c.rotation=Q.Slerp(c.rotation,Q.FromToRotation(c.position-b.position,dir)*c.rotation,blend);
        }
    }
}
