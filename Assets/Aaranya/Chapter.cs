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
        GUI.matrix=Matrix4x4.TRS(new V((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,V.one*scale);
        Color mint=C("93E7C4"),muted=C("96AEAC");
        void TextAt(string value,float x,float y,int size,Color color,bool center=false){
            var style=new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=size>50?FontStyle.Bold:FontStyle.Normal,
                alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft};
            style.normal.textColor=color;
            GUI.Label(new Rect(x,y,center?1280:1170-x,size*1.6f),value,style);
        }
        bool Choice(string label,float y,bool primary=false){
            float left=credits?441:102;
            var r=new Rect(left,y,397,52);
            bool hover=r.Contains(Event.current.mousePosition);
            Fill(r,hover?Color.white:primary?mint:C("193337"));
            TextAt(label,left+24,y+9,21,hover||primary?C("0E2628"):Color.white);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        if(ending||credits){
            if(fade>=1){
                TextAt("ENQUIRY",0,202,83,Reveal(Color.white,14.5f),true);
                TextAt("CHAPTER 01  —  THE FIRST SIGNAL",0,350,24,Reveal(mint,16f),true);
                TextAt("To be continued...",0,417,20,Reveal(muted,17.8f),true);
                if(credits){
                    if(Choice("Continue exploring",536,true)){credits=false;AudioListener.pause=false;Capture(true);}
                    if(Choice("Main menu",599))ReloadChapter(false);
                }
            }
        }else{
            Fill(new Rect(104,86,60,4),mint);
            TextAt("AARANYA     /     TAMIL NADU",100,104,17,mint);
            TextAt(paused?"PAUSED":"ENQUIRY",95,135,77,Color.white);
            TextAt(choosingPoint?"01    LOAD CHECKPOINT":"01    THE FIRST SIGNAL",102,260,22,muted);
            Fill(new Rect(620,96,1,528),C("315056"));
            TextAt("FIELD MANUAL     /     03",700,148,18,mint);
            string[] keys={"W A S D       Move","SHIFT          Run","E                 Interact","R                 Read a document","L                 Open or stow laptop","T                 Use laptop terminal","F                 Flashlight","ESC             Leave interaction or pause"};
            for(int i=0;i<keys.Length;i++)TextAt(keys[i],700,210+i*43,19,Color.white);
            if(choosingPoint){
                if(selectedPoint>=0){
                    TextAt("Load "+locations[selectedPoint]+"?",102,314,23,Color.white);
                    TextAt("This replaces Continue. Other checkpoints stay.",102,361,17,muted);
                    if(Choice("Load checkpoint",410,true))LoadPoint();
                    if(Choice("Cancel",474))selectedPoint=-1;
                }else{
                    for(int i=0;i<locations.Length;i++){
                        float y=312+i*60;
                        if(PlayerPrefs.HasKey(Slot(i))){
                            if(Choice("0"+(i+1)+"     "+locations[i],y))selectedPoint=i;
                        }else TextAt("0"+(i+1)+"     "+locations[i]+"   /   Undiscovered",118,y+10,17,muted);
                    }
                    if(Choice("Back",552))choosingPoint=false;
                }
            }else if(confirmReset){
                TextAt("Erase Continue and all checkpoints?",102,321,22,Color.white);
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
            TextAt("LOCAL SAVE    /    Automatic checkpoints",102,635,16,muted);
        }
        GUI.matrix=old;
    }
}
