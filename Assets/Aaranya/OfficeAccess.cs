using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using V=UnityEngine.Vector3;

public sealed partial class Courtyard
{
    const string Site="https://aaranya-access.vercel.app/";
    readonly Transform[] sliders=new Transform[2];
    UnityEngine.UI.Text readerDisplay;
    Light readerLight,canopyLight;
    bool unlocked,checking;
    string pairing;
    float pairDeadline;
    bool priorBackground;
    string syncState="";
    void CopyGameLink(){
        if(pairing==null){
            priorBackground=Application.runInBackground;
            Application.runInBackground=true;
            pairing=System.Guid.NewGuid().ToString("N");
            pairDeadline=Time.realtimeSinceStartup+600;
            StartCoroutine(WatchDoor(pairing));
        }
        pairDeadline=Time.realtimeSinceStartup+600;
        GUIUtility.systemCopyBuffer=Site+"#link="+pairing;
        copiedUntil=Time.unscaledTime+2;
    }
    void StopPairing(){
        if(pairing==null)return;
        Application.runInBackground=priorBackground;
        pairing=null;
        syncState="";
    }
    IEnumerator WatchDoor(string id){
        while(id==pairing && !unlocked && Time.realtimeSinceStartup<pairDeadline){
            string payload="{\"action\":\"status\",\"link\":\""+id+"\"}";
            using(var req=UnityWebRequest.Post(Site+"api/verify",payload,"application/json")){
                req.timeout=8;req.redirectLimit=0;
                yield return req.SendWebRequest();
                if(id!=pairing || unlocked)yield break;
                bool online=req.result==UnityWebRequest.Result.Success && req.responseCode==200;
                if(online && IsGranted(req)){
                    yield return OpenDoor();
                    yield break;
                }
                syncState=online?"Waiting for browser":"Offline · reconnecting";
            }
            yield return new WaitForSecondsRealtime(2);
        }
        if(id==pairing){
            StopPairing();
            notice="Link expired. Copy a new link.";
        }
    }
    static bool IsGranted(UnityWebRequest req){
        try{return JsonUtility.FromJson<Decision>(req.downloadHandler.text)?.granted==true;}
        catch(System.ArgumentException){return false;}
    }
    float grantUntil,copiedUntil;
    int session;
    string digits="",notice="";
    [System.Serializable] sealed class Decision { public bool granted=false; }

    void BuildVestibule(){
        // Keep the through passage clear from the landing to the back wall.
        for(int side=-1;side<=1;side+=2){
            Block(wall,side*13,5,22,18,10,5,true);
            Block(stone,side*11.75f,.37f,19.35f,20.5f,.74f,.4f,true);
            Block(wall,side*2.75f,2.12f,19.65f,2.5f,2.84f,.3f,true);
            Block(steel,side*1.47f,2.12f,19.06f,.06f,2.84f,.39f,true);
            Block(steel,side*3.95f,.8f,22,.09f,.16f,4.4f);
        }
        Block(wall,0,6.77f,22,8,6.46f,5,true);
        Block(stone,0,.36f,22,8,.72f,5.12f,true);
        // Open threshold to the main corridor.
        Block(steel,0,3.49f,19.02f,3,.1f,.37f);
        Block(steel,0,3.5f,22,1.45f,.07f,.26f);
        Lamp(new(0,3.22f,22),C("A2C7CB"),2.8f,5);
    }

    void BuildSlider(int side){
        var root=new GameObject(side<0?"Left slider":"Right slider").transform;
        root.SetParent(transform,false);
        root.localPosition=new(side*.72f,2.1f,19);
        sliders[side<0?0:1]=root;
        void Piece(Surface surface,float x,float y,float z,float w,float h,float d){
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name=surface.mat.name;
            part.transform.SetParent(root,false);
            part.transform.localPosition=new(x,y,z);
            part.transform.localScale=new(w,h,d);
            part.GetComponent<Renderer>().sharedMaterial=surface.mat;
            part.GetComponent<BoxCollider>().enabled=false;
        }
        root.gameObject.AddComponent<BoxCollider>().size=new(1.44f,2.76f,.17f);
        Piece(glass[0],0,0,0,1.42f,2.76f,.085f);
        Piece(steel,0,-1.24f,0,1.44f,.24f,.13f);
        Piece(steel,0,1.3f,0,1.44f,.1f,.13f);
        Piece(steel,-side*.68f,0,0,.08f,2.76f,.14f);
        Piece(rust,-side*.54f,-.1f,-.116f,.045f,.72f,.045f);
        foreach(float y in new[]{-.42f,.22f})Piece(rust,-side*.54f,y,-.08f,.045f,.045f,.09f);
    }

    void OpenPad(){
        if(!powered)return;
        panel=true;kit.inspect=false;Capture(false);
        digits=notice="";copiedUntil=0;
        terminal.PlayOneShot(lockTone,.34f);
    }
    void ClosePad(){
        dragLink=false;session++;panel=false;checking=false;digits="";
        Capture(Application.isFocused);
    }
    void ReadPad(Keyboard k){
        if(k.escapeKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame){ClosePad();return;}
        if(readerZoom>.95f&&DragLink())return;
        if(Mouse.current.leftButton.wasPressedThisFrame && readerZoom>.95f){
            string action=HitReader();
            if(action!=null){PressKey(action);return;}
        }
        if(checking)return;
        if(k.backspaceKey.wasPressedThisFrame)PressKey("DEL");
        for(int i=0;i<10;i++){
            // The top row is ordered 1 through 9, then 0 in Unity.
            Key number=i==0?Key.Digit0:(Key)((int)Key.Digit1+i-1);
            if(k[number].wasPressedThisFrame||
               k[(Key)((int)Key.Numpad0+i)].wasPressedThisFrame)PressKey(i.ToString());
        }
        if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame)PressKey("ENTER");
    }
    void PressKey(string key){
        if(checking||!panel)return;
        Touch(key);
        notice="";
        if(key=="ENTER"){
            if(digits.Length==4)StartCoroutine(VerifyPin(session));
            else notice="Enter all four digits";
            return;
        }
        if(key=="DEL"){if(digits.Length>0)digits=digits.Substring(0,digits.Length-1);}
        else if(digits.Length<4)digits+=key;
        terminal.PlayOneShot(switchClick,.11f);
    }

    IEnumerator VerifyPin(int id){
        checking=true;
        using var req=UnityWebRequest.Post(Site+"api/verify","{\"pin\":\""+digits+"\"}","application/json");
        digits="";
        req.timeout=10;req.redirectLimit=0;
        yield return req.SendWebRequest();
        if(session!=id||!panel)yield break;
        checking=false;
        bool approved=false;
        if(req.result==UnityWebRequest.Result.Success && req.responseCode==200){
            approved=IsGranted(req);
        }
        if(!approved){
            notice=req.responseCode switch{
                403=>"Incorrect code. Try again.",
                429=>"Too many attempts. Wait a minute.",
                _=>"Service unavailable. Check connection."
            };
            terminal.PlayOneShot(lockTone,.48f);
            yield break;
        }
        yield return OpenDoor();
    }
    IEnumerator OpenDoor(){
        if(unlocked)yield break;
        unlocked=true;
        StopPairing();
        ClosePad();
        grantUntil=Time.time+3;
        readerDisplay.text="GRANTED";
        readerDisplay.color=readerLight.color=canopyLight.color=C("73FFBC");
        red.mat.color=C("159F62");
        red.mat.SetColor("_EmissionColor",Color.green*3);
        terminal.PlayOneShot(latch,.7f);
        for(float t=0;t<1;t+=Time.deltaTime/1.45f){
            Slide(Mathf.SmoothStep(0,1,t));
            yield return null;
        }
        Slide(1);
    }
    void Slide(float f){
        for(int i=0;i<2;i++)
            sliders[i].localPosition=new((i==0?-1:1)*(.72f+1.42f*f),2.1f,19);
    }

    static readonly string[] Keys={"1","2","3","4","5","6","7","8","9","DEL","0","ENTER"};
}
