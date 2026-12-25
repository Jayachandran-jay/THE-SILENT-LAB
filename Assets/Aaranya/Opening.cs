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
    const float GateBlendStart=45.85f,GateBlendEnd=47.13f,TitleStart=47.32f;
    Material titleKey;
    RenderTexture titleFrame;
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
        cam.transform.localPosition=Vector3.up*1.64f-Vector3.forward*(.42f*(1-amount));
        cam.fieldOfView=Mathf.Lerp(59,66,amount);
    }
    void ReleaseTitle(){
        if(titleFrame){titleFrame.Release();Destroy(titleFrame);titleFrame=null;}
        if(titleKey){Destroy(titleKey);titleKey=null;}
    }

    IEnumerator Start()
    {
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
            if(shader&&shader.isSupported)titleKey=new Material(shader);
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
                    if(titleKey&&time>=TitleStart){
                        if(!titleFrame){
                            titleFrame=new RenderTexture(film.texture.width,film.texture.height,0,RenderTextureFormat.ARGB32);
                            titleFrame.Create();
                        }
                        Graphics.Blit(film.texture,titleFrame,titleKey);
                        titleOpacity=Mathf.SmoothStep(0,1,Mathf.InverseLerp(TitleStart,TitleStart+.28f,time));
                    }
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
                titleOpacity=Mathf.MoveTowards(titleOpacity,0,Time.unscaledDeltaTime/.7f);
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
                GUI.DrawTexture(screen,film.texture,ScaleMode.ScaleToFit,true);
            }
        }
        if(titleFrame&&titleOpacity>0){
            GUI.color=new Color(1,1,1,titleOpacity);
            GUI.DrawTexture(screen,titleFrame,ScaleMode.ScaleToFit,true);
        }
        GUI.color=Color.white;
        if(film&&film.texture&&Time.realtimeSinceStartup-filmStart<4)
            GUI.Label(new Rect(Screen.width-138,Screen.height-42,130,30),"Space   Skip intro");
    }
}
