using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

public sealed partial class Courtyard
{
    bool opening=true;
    VideoPlayer film;
    float filmStart,gameBlend,titleOpacity;
    // The closing title replaces the gate shot at 47.23 s in AaranyaOpening.webm.
    const float GateBlendStart=45.85f,GateBlendEnd=47.13f,TitleStart=46.8f;
    Material cleanupMaterial;
    RenderTexture cleanFrame;
    AudioSource[] sceneAudio;
    float[] sceneLevels;
    void PrepareGame(){
        EnterCourtyard();
        BuildClimate();
        RestoreChapter();
        cam.transform.localRotation=Quaternion.Euler(pitch,0,0);
    }
    void BlendGame(float amount){
        gameBlend=amount;
        for(int i=0;i<sceneAudio.Length;i++)
            if(sceneAudio[i])sceneAudio[i].volume=sceneLevels[i]*amount;
        cam.transform.localPosition=Vector3.up*1.64f;
        cam.fieldOfView=Mathf.Lerp(59,66,amount);
    }
    void UpdateOpeningFrame(){
        if(!cleanupMaterial || gameBlend>=1)return;
        var previous=RenderTexture.active;
        try{
            var source=film.texture;
            if(!cleanFrame){
                cleanFrame=new RenderTexture(source.width,source.height,0,RenderTextureFormat.ARGB32);
                if(!cleanFrame.Create())throw new System.InvalidOperationException("Cannot allocate video frame");
            }
            Graphics.Blit(source,cleanFrame,cleanupMaterial);
        }catch(System.Exception error){
            ReleaseTitle();
            Debug.LogWarning("Using original opening video. "+error.Message);
        }finally{
            RenderTexture.active=previous;
        }
    }
    void ReleaseTitle(){
        if(cleanFrame){cleanFrame.Release();Destroy(cleanFrame);cleanFrame=null;}
        if(cleanupMaterial){Destroy(cleanupMaterial);cleanupMaterial=null;}
    }

    IEnumerator Start()
    {
        PrepareMenu();
        Capture(false);
        title=PlayerPrefs.GetInt("Aaranya.RestartOnce",0)==0;
        PlayerPrefs.DeleteKey("Aaranya.RestartOnce");
        if(loadOnRestart!=null){
            pending=loadOnRestart;loadOnRestart=null;continuing=true;title=false;
        }
        while(title)yield return null;
        Capture(true);
        cam=Camera.main;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=Color.black;
        string path=Path.Combine(Application.streamingAssetsPath,"AaranyaOpening.webm");
        if(!continuing&&File.Exists(path)){
            film=gameObject.AddComponent<VideoPlayer>();
            film.playOnAwake=false;
            film.isLooping=false;
            film.renderMode=VideoRenderMode.APIOnly;
            film.source=VideoSource.Url;
            film.url=path;
            film.audioOutputMode=VideoAudioOutputMode.Direct;
            film.waitForFirstFrame=true;
            bool finished=false;
            film.loopPointReached+=_=>finished=true;
            film.errorReceived+=(_,message)=>{
                Debug.LogWarning("Opening playback failed: "+message);
                finished=true;
            };
            film.Prepare();
            // Build once before playback. Keep scene audio separate from direct movie audio.
            PrepareGame();
            sceneAudio=GetComponentsInChildren<AudioSource>();
            sceneLevels=System.Array.ConvertAll(sceneAudio,a=>a.volume);
            BlendGame(0);
            var shader=Resources.Load<Shader>("OpeningTitle");
            if(shader&&shader.isSupported)cleanupMaterial=new Material(shader);
            bool playing=false;
            double lastFrame=-1,lastTime=-1;
            float progress=Time.realtimeSinceStartup;
            bool skipped=false;
            while(!finished){
                yield return null;
                if(Keyboard.current?.spaceKey.wasPressedThisFrame==true){skipped=true;break;}
                if(finished)break;
                if(playing&&film.texture){
                    float time=(float)film.time;
                    float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(GateBlendStart,GateBlendEnd,time));
                    BlendGame(Mathf.Max(blend,gameBlend));
                    UpdateOpeningFrame();
                    if(time>=TitleStart)
                        titleOpacity=Mathf.SmoothStep(0,1,Mathf.InverseLerp(TitleStart,TitleStart+.55f,time));
                }
                if(!playing && film.isPrepared){
                    playing=true;
                    filmStart=Time.realtimeSinceStartup;
                    film.Play();
                }
                if(!Application.isFocused||film.frame!=lastFrame||film.time!=lastTime){
                    lastFrame=film.frame;
                    lastTime=film.time;
                    progress=Time.realtimeSinceStartup;
                }
                if(Time.realtimeSinceStartup-progress>12){
                    Debug.LogWarning("Opening stalled. Continuing to the gate.");
                    break;
                }
            }
            if(skipped&&film.isPlaying)film.Pause();
            float from=gameBlend;
            if(from<1&&film.texture&&skipped){
                for(float t=0;t<1;t+=Time.unscaledDeltaTime/.45f){
                    BlendGame(Mathf.SmoothStep(from,1,t));
                    yield return null;
                }
            }
            BlendGame(1);
            film.Stop();
            while(titleOpacity>0){
                titleOpacity=Mathf.MoveTowards(titleOpacity,0,Time.unscaledDeltaTime/1.1f);
                yield return null;
            }
            ReleaseTitle();
            Destroy(film);
            film=null;
            sceneAudio=null;sceneLevels=null;
        }else{
            if(!continuing)Debug.LogWarning("Opening video unavailable. Continuing to the gate.");
            PrepareGame();
        }
        started=Time.time;
        Capture(true);
        opening=false;
    }

    void DrawOpening()
    {
        var screen=new Rect(0,0,Screen.width,Screen.height);
        if(gameBlend<1){
            if(!film||!film.texture){
                GUI.color=Color.black;
                GUI.DrawTexture(screen,Texture2D.whiteTexture);
            }else{
                float aspect=(float)film.texture.width/film.texture.height;
                float w=Mathf.Min(screen.width,screen.height*aspect),h=w/aspect;
                float x=(screen.width-w)*.5f,y=(screen.height-h)*.5f;
                GUI.color=new Color(0,0,0,1-gameBlend);
                if(y>0){
                    GUI.DrawTexture(new Rect(0,0,screen.width,y),Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(0,y+h,screen.width,y),Texture2D.whiteTexture);
                }
                if(x>0){
                    GUI.DrawTexture(new Rect(0,0,x,screen.height),Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x+w,0,x,screen.height),Texture2D.whiteTexture);
                }
                GUI.color=new Color(1,1,1,1-gameBlend);
                Texture frame=cleanFrame && cleanFrame.IsCreated() ? (Texture)cleanFrame : film.texture;
                GUI.DrawTexture(screen,frame,ScaleMode.ScaleToFit,true);
                float time=(float)film.time;
                if(time<4.1f) OpeningCaption(x,y,w,h,time,0,4.1f,"TAMIL NADU    /    INDIA","Coimbatore");
                else if(time<9.4f) OpeningCaption(x,y,w,h,time,4.6f,9.4f,"SECURE MESSAGE    /    IRONCULT-03","Report to the rendezvous. Come alone.");
                else if(time>=30 && time<36.8f){
                    if(time<33.4f) OpeningCaption(x,y,w,h,time,30,33.4f,"AARANYA    /    03:01:00 IST","Power lost. All cameras offline.");
                    else OpeningCaption(x,y,w,h,time,33.4f,36.8f,"AARANYA    /    03:01:12 IST","File transfer started. 48 MB sent.");
                }else if(time>=41)
                    OpeningCaption(x,y,w,h,time,41,45.85f,"FIELD ORDER    /    IRONCULT-03","Restore power. Find the security room.");
            }
        }
        if(titleOpacity>0)
            OpeningCaption(0,0,screen.width,screen.height,1,0,2,"CH-1","AARANYA-THE UNKNOWN",true);
        GUI.color=Color.white;
        if(film&&film.texture&&Time.realtimeSinceStartup-filmStart<4)
            GUI.Label(new Rect(Screen.width-138,Screen.height-42,130,30),"Space   Skip intro");
    }

    void OpeningCaption(float x,float y,float w,float h,float time,float start,float end,string tag,string line,bool chapter=false){
        if(Event.current.type!=EventType.Repaint)return;
        float alpha=chapter?titleOpacity:(1-gameBlend)*Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(time-start,end-time)/.42f));
        if(alpha<=0)return;
        float scale=Mathf.Min(w/1280f,h/720f);
        x+=w*.055f;
        y+=h*(chapter?.71f:.105f);
        var style=new GUIStyle(GUI.skin.label){padding=new RectOffset(),alignment=TextAnchor.MiddleLeft};
        void Line(string value,float offset,int size,Color ink){
            style.fontSize=Mathf.RoundToInt(size*scale);
            style.fontStyle=FontStyle.Bold;
            style.normal.textColor=Color.white;
            var box=new Rect(x+18*scale,y+offset*scale,900*scale,(size+12)*scale);
            GUI.color=new Color(0,0,0,.9f*alpha);
            GUI.Label(new Rect(box.x+scale,box.y+2*scale,box.width,box.height),value,style);
            GUI.color=new Color(ink.r,ink.g,ink.b,alpha);
            GUI.Label(box,value,style);
        }
        GUI.color=new Color(.56f,.91f,.78f,alpha);
        GUI.DrawTexture(new Rect(x,y+6*scale,3*scale,(chapter?78:58)*scale),Texture2D.whiteTexture);
        Line(tag,0,16,C("93E7C4"));
        Line(line,25,chapter?48:26,Color.white);
    }
}
