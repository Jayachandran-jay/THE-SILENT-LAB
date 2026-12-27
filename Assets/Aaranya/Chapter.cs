using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    const string SaveKey="Aaranya.Chapter01.v1";
    [System.Serializable] class Checkpoint {
        public V position;
        public float yaw,pitch,weather,explored;
        public bool power,door,hammer,hatch,torch,finished;
        public int evidence;
    }
    bool title=true,paused,confirmReset,continuing,credits,finished;
    bool ending;
    const float ExplorationSeconds=10f,FadeStart=9f,BlackAt=14f,ChoicesAt=21f;
    float endTime,nextSave,explored,preEndingVolume;
    bool finaleArmed;
    int lastProgress=-1;
    Checkpoint pending;
    static readonly string[] locations={"Generator","Office entrance","Security room","H-02 hatch"};
    static string Slot(int index)=>SaveKey+".point."+index;
    static Checkpoint loadOnRestart;
    bool choosingPoint;
    int selectedPoint=-1,noticePoint=-1,visited;
    float checkpointNotice;
    void ClearChapter(){
        PlayerPrefs.DeleteKey(SaveKey);
        for(int i=0;i<locations.Length;i++)PlayerPrefs.DeleteKey(Slot(i));
        PlayerPrefs.Save();
    }
    void CheckLocation(){
        if(ending||tryingHatch||starting||operating||!player.isGrounded)return;
        V p=player.transform.position;
        int index=-1;
        if(p.z>=11.2f&&p.z<14.6f&&Abs(p.x-LeverCentre.x)<1.6f)index=0;
        else if(p.z>=16&&p.z<19&&Abs(p.x)<3)index=1;
        else if(unlocked&&p.z>38.3f&&p.z<42&&Abs(p.x)<2.4f)index=2;
        else if(unlocked&&Abs(p.x-HatchCentre.x)<.85f&&p.z>39.6f&&p.z<40.68f)index=3;
        if(index<0||(visited&(1<<index))!=0)return;
        visited|=1<<index;
        SaveChapter(index);
        noticePoint=index;
        checkpointNotice=Time.time+2.4f;
    }
    void LoadPoint(){
        var point=JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(Slot(selectedPoint)));
        if(point==null)return;
        choosingPoint=false;selectedPoint=-1;
        if(paused){loadOnRestart=point;ReloadChapter(false);}
        else {pending=point;continuing=true;title=false;}
    }
    void SaveChapter(int index=-1){
        if(!player||opening||NeedsRestart||tryingHatch||starting||operating)return;
        var state=new Checkpoint{position=player.transform.position,yaw=yaw,pitch=pitch,
            power=powered,door=unlocked,hammer=hasHammer,hatch=hatchBroken,
            evidence=signal.Progress,weather=weatherClock,explored=explored,torch=torch.enabled,finished=finished};
        string data=JsonUtility.ToJson(state);
        PlayerPrefs.SetString(SaveKey,data);
        if(index>=0)PlayerPrefs.SetString(Slot(index),data);
        PlayerPrefs.Save();
        nextSave=Time.time+20;
    }
    void RestoreChapter(){
        for(int i=0;i<locations.Length;i++)
            if(PlayerPrefs.HasKey(Slot(i)))visited|=1<<i;
        var s=pending;
        if(s==null)return;
        if(s.door){
            unlocked=true;Slide(1);
            readerDisplay.text="GRANTED";
            readerDisplay.color=readerLight.color=canopyLight.color=C("73FFBC");
            red.mat.SetColor("_EmissionColor",Color.green*3);
        }
        if(s.power){
            pull=1;motorSound.Play();
            EnableSitePower();
        }
        signal.Restore(s.evidence);
        hasHammer=s.hammer;
        hammer.gameObject.SetActive(!hasHammer);
        if(s.hatch){HammerStrike(3.15f,0);hatchFound=true;}
        finished=s.finished;
        explored=Clamp(s.explored,0,ExplorationSeconds);
        finaleArmed=explored>0;
        weatherClock=s.weather;
        torch.enabled=s.torch;
        player.enabled=false;
        player.transform.position=s.position;
        yaw=s.yaw;pitch=s.pitch;
        player.transform.rotation=Quaternion.Euler(0,yaw,0);
        player.enabled=true;
        pending=null;
    }
    void PauseChapter(bool value){
        paused=value;confirmReset=false;
        Time.timeScale=value?0:1;
        AudioListener.pause=value;
        Capture(!value);
        if(value)SaveChapter();
    }
    void ReloadChapter(bool restart){
        if(restart)ClearChapter();
        PlayerPrefs.SetInt("Aaranya.RestartOnce",restart?1:0);
        PlayerPrefs.Save();
        Time.timeScale=1;AudioListener.pause=false;
        int index=gameObject.scene.buildIndex;
        if(index>=0){
            SceneManager.LoadScene(index);
            return;
        }
        string path=string.IsNullOrEmpty(gameObject.scene.path)?"Assets/Scenes/Aaranya.unity":gameObject.scene.path;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall+=()=>{
            if(UnityEditor.EditorApplication.isPlaying)
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path,
                    new LoadSceneParameters(LoadSceneMode.Single));
        };
#else
        SceneManager.LoadScene(path);
#endif
    }
    void ChapterTick(){
        CheckLocation();
        int state=signal.Progress*32+(powered?1:0)+(unlocked?2:0)+(hasHammer?4:0)+(hatchBroken?8:0);
        if(!tryingHatch&&!operating&&!starting&&(state!=lastProgress||Time.time>=nextSave)){
            SaveChapter();lastProgress=state;
        }
        if(ending){
            float age=Time.time-endTime;
            AudioListener.volume=preEndingVolume*(1-SmoothStep(0,1,InverseLerp(FadeStart,BlackAt,age)));
            if(age>=ChoicesAt){
                finished=true;ending=false;credits=true;kit.inspect=false;
                SaveChapter();Capture(false);AudioListener.pause=true;AudioListener.volume=preEndingVolume;
            }
            return;
        }
        if(finished||!hatchBroken||!signal.Located||tryingHatch)return;
        // Once armed, walking away from the hatch will not cancel the finale.
        if(!finaleArmed&&V.Distance(player.transform.position,HatchCentre)<2.65f)finaleArmed=true;
        if(!finaleArmed||reading||readBlend>0||activeShell!=null||panel||operating||
           deskView>0||lapView>0||leverView>0||readerZoom>0)return;
        explored+=Time.deltaTime;
        if(explored>=ExplorationSeconds){
            preEndingVolume=AudioListener.volume;
            ending=true;endTime=Time.time;kit.inspect=true;
            gear.PlayOneShot(lockTone,.5f);
        }
    }
    string Transmission(){
        float age=Time.time-endTime;
        string message="FIELD-03   /   INCOMING MESSAGE";
        if(age>1.7f)message+="\n \nACTIVE PERSONNEL DETECTED: 01";
        if(age>3.1f)message+="\nLOCATION: BASEMENT B2";
        if(age>4.6f)message+="\n \nIDENTITY: IRONCULT-03";
        return message;
    }
    Texture2D chapterArt,menuIdle,menuActive,menuWordmark;
    Font menuRegular,menuBold,menuCode;
    AudioSource uiSpeaker;
    AudioClip uiTick,uiClick;
    string hoverItem;
    bool menuSound;
    void PrepareMenu(){
        menuRegular=Resources.Load<Font>("DejaVuSansCondensed");
        menuBold=Resources.Load<Font>("DejaVuSansCondensed-Bold");
        menuCode=Resources.Load<Font>("DejaVuSansMono");
        menuWordmark=Resources.Load<Texture2D>("AaranyaWordmark");
        // Read the original PNG beside the opening movie on desktop.
        string path=System.IO.Path.Combine(Application.streamingAssetsPath,"ChapterBackdrop.png");
        try{
            byte[] png=System.IO.File.ReadAllBytes(path);
            chapterArt=new Texture2D(2,2,TextureFormat.RGB24,false){
                name="Aaranya menu backdrop",wrapMode=TextureWrapMode.Clamp
            };
            if(!ImageConversion.LoadImage(chapterArt,png,true))
                throw new System.IO.InvalidDataException("PNG decode failed");
        }catch(System.Exception ex){
            if(chapterArt)Destroy(chapterArt);
            chapterArt=null;
            Debug.LogError($"Cannot display menu background at {path}. {ex.Message}");
        }
        menuSound=PlayerPrefs.GetInt("Aaranya.MenuSound",1)!=0;
        uiSpeaker=gameObject.AddComponent<AudioSource>();
        uiSpeaker.playOnAwake=false;
        uiSpeaker.ignoreListenerPause=true;
        uiSpeaker.spatialBlend=0;
        uiTick=MenuEffect(false);
        uiClick=MenuEffect(true);
        menuIdle=ButtonArt(false);
        menuActive=ButtonArt(true);
    }
    static AudioClip MenuEffect(bool press){
        const int rate=44100;
        float[] data=new float[press?6100:2400];
        var noise=new System.Random(351);
        for(int i=0;i<data.Length;i++){
            float t=i/(float)rate;
            float tap=(float)noise.NextDouble()-.5f;
            data[i]=Min(1,t*2600)*(tap*Exp(-380*t)+.32f*Sin(2*PI*t*(press?560:1290))*Exp(-94*t));
            if(press)data[i]+=.38f*Sin(2*PI*t*(194-400*t))*Exp(-45*t);
        }
        var clip=AudioClip.Create(press?"Relay click":"Selector tick",data.Length,1,rate,false);
        clip.SetData(data,0);
        return clip;
    }
    static Texture2D ButtonArt(bool active){
        var t=new Texture2D(700,104,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[700*104];
        Color a=active?C("56FFF5"):C("102931"),b=active?C("16AFB5"):C("041016");
        Color border=active?C("BCFFFF"):C("39717A");
        for(int y=0;y<104;y++)for(int x=0;x<700;x++){
            float dx=x-y*.22f,edge=Min(Min(dx,676-dx),Min(y,103-y));
            if(edge<0)continue;
            var color=edge<2?border:Color.Lerp(a,b,x/700f);
            if(dx<8)color=active?Color.white:C("59C6C8");
            color.a=active?1:.92f;
            pixels[y*700+x]=color;
        }
        t.SetPixels32(pixels);t.Apply(false,true);return t;
    }
    void ReleaseMenu(){
        Destroy(chapterArt);Destroy(menuIdle);Destroy(menuActive);Destroy(uiTick);Destroy(uiClick);
    }
    void DrawChapter(){
        var old=GUI.matrix;
        float scale=Min(Screen.width/1280f,Screen.height/720f);
        void Fill(Rect r,Color color){
            GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
        }
        float age=Time.time-endTime;
        float fade=ending?SmoothStep(0,1,InverseLerp(FadeStart,BlackAt,age)):paused?.88f:1;
        Color Reveal(Color c,float start){
            c.a=credits?1:SmoothStep(0,1,InverseLerp(start,start+1.6f,age));
            return c;
        }
        Fill(new Rect(0,0,Screen.width,Screen.height),ending||credits?new Color(0,0,0,fade):new Color(.014f,.045f,.055f,fade));
        if(!ending&&!credits&&chapterArt){
            GUI.color=Color.white;
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),chapterArt,ScaleMode.ScaleAndCrop,false);
            Fill(new Rect(0,0,Screen.width,Screen.height),new Color(0,.02f,.035f,.22f));
        }
        GUI.matrix=Matrix4x4.TRS(new V((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,V.one*scale);
        Color mint=C("93E7C4"),muted=C("96AEAC");
        void TextAt(string value,float x,float y,int size,Color color,bool center=false){
            var style=new GUIStyle(GUI.skin.label){fontSize=size,font=size>=19?menuBold:menuRegular,fontStyle=FontStyle.Normal,
                alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft};
            style.normal.textColor=color;
            GUI.Label(new Rect(x,y,center?1280:1170-x,size*1.6f),value,style);
        }
        string underCursor=null;
        bool Choice(string label,float y,bool primary=false){
            float left=credits?465:424;
            var r=new Rect(left,y,350,52);
            bool hover=r.Contains(Event.current.mousePosition);
            if(hover)underCursor=label;
            bool active=hover || primary && hoverItem==null;
            if(hover)r.x+=5;
            bool held=hover && Mouse.current!=null && Mouse.current.leftButton.isPressed;
            GUI.color=held?new Color(.68f,.84f,.89f):Color.white;
            GUI.DrawTexture(r,active?menuActive:menuIdle);
            GUI.color=Color.white;
            TextAt(active?">":"·",r.x+23,y+9,20,active?C("06151B"):mint);
            TextAt(label,r.x+50,y+10,19,active?C("06151B"):Color.white);
            if(!GUI.Button(new Rect(left,y,350,52),GUIContent.none,GUIStyle.none))return false;
            if(menuSound)uiSpeaker.PlayOneShot(uiClick,.65f);
            return true;
        }
        if(ending||credits){
            if(fade>=1){
                TextAt("AARANYA-THE UNKNOWN",0,202,72,Reveal(Color.white,14.5f),true);
                TextAt("CH-1",0,350,24,Reveal(mint,16f),true);
                TextAt("To be continued...",0,417,20,Reveal(muted,17.8f),true);
                if(credits){
                    if(Choice("Continue exploring",536,true)){credits=false;AudioListener.pause=false;Capture(true);}
                    if(Choice("Main menu",599))ReloadChapter(false);
                }
            }
        }else{
            Color accent=C("FF5159");
            void Caption(string value,float x,float y,float width,int size,Color color,bool bold=false){
                var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,fontSize=size,
                    font=size<=14?menuCode:bold?menuBold:menuRegular,fontStyle=FontStyle.Normal};
                style.normal.textColor=color;
                GUI.Label(new Rect(x,y,width,size*1.5f),value,style);
            }
            Fill(new Rect(410,58,806,149),new Color(.008f,.033f,.045f,.46f));
            Fill(new Rect(424,75,4,104),accent);
            if(menuWordmark)
                GUI.DrawTexture(new Rect(450,71,459,72),menuWordmark,ScaleMode.ScaleToFit);
            else Caption("AARANYA",444,46,480,82,Color.white,true);
            Caption("T H E    U N K N O W N",451,151,470,21,accent,true);
            Caption("CH-1    /    TAMIL NADU",946,90,300,16,mint,true);
            Caption("IRONCULT-03    /    FIELD UNIT",946,119,320,14,muted);
            Caption("Investigate the Aaranya blackout.",946,150,324,16,Color.white);
            Fill(new Rect(424,207,792,1),C("31616B"));
            Fill(new Rect(410,230,384,395),new Color(.008f,.033f,.045f,.62f));
            string section=choosingPoint?"CHECKPOINTS":confirmReset?"CONFIRM RESTART":paused?"PAUSED":"MAIN MENU";
            Caption(section,426,241,380,28,Color.white,true);
            Fill(new Rect(426,291,50,3),accent);
            Fill(new Rect(812,241,404,383),new Color(.012f,.052f,.069f,.85f));
            Fill(new Rect(812,241,404,2),mint);
            Caption("FIELD MANUAL",837,255,255,19,mint,true);
            string[] keys={"W A S D","SHIFT","E","R","L","T","F","ESC"};
            string[] actions={"Move","Run","Interact / collect","Read document","Open or stow laptop","Use terminal","Headlamp","Leave interaction / pause"};
            for(int i=0;i<keys.Length;i++){
                float yy=302+38*i;
                Fill(new Rect(838,yy,80,27),C("18333B"));
                Caption(keys[i],848,yy+2,77,14,Color.white,true);
                Caption(actions[i],936,yy,274,17,Color.white);
            }
            if(choosingPoint){
                if(selectedPoint>=0){
                    TextAt("Load "+locations[selectedPoint]+"?",426,314,20,Color.white);
                    TextAt("This replaces Continue. Other checkpoints stay.",426,361,15,muted);
                    if(Choice("Load checkpoint",410,true))LoadPoint();
                    if(Choice("Cancel",474))selectedPoint=-1;
                }else{
                    for(int i=0;i<locations.Length;i++){
                        float y=312+i*60;
                        if(PlayerPrefs.HasKey(Slot(i))){
                            if(Choice("0"+(i+1)+"     "+locations[i],y))selectedPoint=i;
                        }else TextAt("0"+(i+1)+"     "+locations[i]+"   /   Undiscovered",442,y+10,16,muted);
                    }
                    if(Choice("Back",552))choosingPoint=false;
                }
            }else if(confirmReset){
                TextAt("Erase Continue and all checkpoints?",426,321,19,Color.white);
                if(Choice("Restart chapter",390,true)){
                    if(paused)ReloadChapter(true);
                    else {ClearChapter();title=false;confirmReset=false;}
                }
                if(Choice("Cancel",454))confirmReset=false;
            }else if(paused){
                if(Choice("Resume",330,true))PauseChapter(false);
                if(Choice("Checkpoints",394))choosingPoint=true;
                if(Choice("Restart chapter",458))confirmReset=true;
                if(Choice("Save and return to menu",522)){SaveChapter();ReloadChapter(false);}
            }else{
                bool saved=PlayerPrefs.HasKey(SaveKey);
                if(saved&&Choice("Continue",330,true)){
                    pending=JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(SaveKey));
                    continuing=pending!=null;title=false;
                }
                if(saved&&Choice("Checkpoints",394))choosingPoint=true;
                if(Choice("New game",saved?458:330,!saved)){if(saved)confirmReset=true;else title=false;}
                if(Choice("Quit",saved?522:394)){
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying=false;
#else
                    Application.Quit();
#endif
                }
            }
            Fill(new Rect(410,645,806,53),new Color(.008f,.033f,.045f,.82f));
            Fill(new Rect(424,645,792,1),C("31616B"));
            Caption("LOCAL SAVE    /    Automatic checkpoints",426,659,450,15,Color.white);
            var soundRect=new Rect(999,654,217,36);
            bool overSound=soundRect.Contains(Event.current.mousePosition);
            if(overSound)underCursor="sound";
            Fill(soundRect,overSound?mint:C("102931"));
            Caption(menuSound?"MENU SOUND     ON":"MENU SOUND     OFF",1021,660,188,15,overSound?Color.black:mint,true);
            if(GUI.Button(soundRect,GUIContent.none,GUIStyle.none)){
                menuSound=!menuSound;
                PlayerPrefs.SetInt("Aaranya.MenuSound",menuSound?1:0);
                PlayerPrefs.Save();
                if(menuSound)uiSpeaker.PlayOneShot(uiClick,.65f);
                else uiSpeaker.Stop();
            }
        }
        if(Event.current.type==EventType.Repaint && hoverItem!=underCursor){
            hoverItem=underCursor;
            if(menuSound && hoverItem!=null)uiSpeaker.PlayOneShot(uiTick,.30f);
        }
        GUI.matrix=old;
    }
}
