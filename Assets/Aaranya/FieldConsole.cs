using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed partial class Courtyard
{
    sealed class ConsoleState
    {
        public string host,entry="",last="";
        public readonly List<string> lines=new();
        public ConsoleState(string device){
            host=device;

        }
        public FirstSignal report,field;
        public string Prompt=>report?.Remote==true?"shiftlead@archive:~$ ":"operator@"+host+":~$ ";
        public int scroll;
        public void Submit(){
            scroll=0;
            string cmd=entry.Trim();
            entry="";
            if(cmd.Length==0)return;
            last=cmd;
            lines.Add(Prompt+cmd);
            var output=report?.Input(cmd)??field?.Field(cmd);
            if(output!=null){
                lines.AddRange(output);
                while(lines.Count>96)lines.RemoveAt(0);
                return;
            }
            if(cmd=="clear"){lines.Clear();return;}
            lines.Add(cmd switch{
                "help"=>"pwd ls cat notes.txt whoami hostname date clear exit"+(report==null?"":" nmap ssh"),
                "pwd"=>"/home/operator",
                "ls"=>"notes.txt",
                "cat notes.txt"=>host=="security-01"?"Power restored to console 01. Two CCTV feeds remain online.":"Field unit offline. No site network connection.",
                "cat 03-17.log"=>"cat: 03-17.log: No such file or directory",
                "nmap"=>"Usage: nmap [options] {target}",
                _ when cmd.StartsWith("nmap ")=>"Network is unreachable",
                "whoami"=>"operator",
                "hostname"=>host,
                "date"=>System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                _=>"Command unavailable in this local session. Type help."
            });
            while(lines.Count>96)lines.RemoveAt(0);
        }
    }
    readonly ConsoleState laptopShell=new("field-03"),deskShell=new("security-01");
    ConsoleState activeShell;
    Keyboard typingKeyboard;
    Font mono;
    bool AtDesk(){
        if(!unlocked||!player)return false;
        var p=player.transform.position;
        return p.z<42.12f && (new Vector2(p.x+1.06f,p.z-42.1f)).sqrMagnitude<4.41f;
    }
    void BeginConsole(Keyboard k,bool desk){
        deskShell.report=signal;
        laptopShell.field=signal;
        activeShell=desk?deskShell:laptopShell;
        if(desk)kit.inspect=false;
        consoleFrame=Time.frameCount;
        if(!mono)mono=Resources.Load<Font>("DejaVuSansMono");
        typingKeyboard=k;
        k.onTextInput+=TypeCharacter;
        gear.PlayOneShot(switchClick,.23f);
    }
    void EndConsole(){
        if(typingKeyboard!=null)typingKeyboard.onTextInput-=TypeCharacter;
        if(activeShell!=null)activeShell.entry="";
        signal.Disconnect();
        typingKeyboard=null;activeShell=null;
        if(kit)kit.ClearStroke();
    }
    void TypeCharacter(char c){
        if(!Application.isFocused||activeShell==null||c<32||c>126||activeShell.entry.Length>=60)return;
        if(Time.frameCount==consoleFrame)return;
        activeShell.scroll=0;
        activeShell.entry+=c;
        kit.Stroke(c);
        gear.PlayOneShot(switchClick,.065f);
    }
    void ConsoleKeys(Keyboard k){
        if(k.escapeKey.wasPressedThisFrame){EndConsole();return;}
        if(k.pageUpKey.wasPressedThisFrame)activeShell.scroll+=10;
        if(k.pageDownKey.wasPressedThisFrame)activeShell.scroll-=10;
        if(k.endKey.wasPressedThisFrame||k.upArrowKey.wasPressedThisFrame||k.backspaceKey.wasPressedThisFrame)activeShell.scroll=0;
        if(k.upArrowKey.wasPressedThisFrame){activeShell.entry=activeShell.last;kit.Stroke('^');}
        if(k.backspaceKey.wasPressedThisFrame)kit.Stroke('\b');
        if(k.backspaceKey.wasPressedThisFrame && activeShell.entry.Length>0)
            activeShell.entry=activeShell.entry.Substring(0,activeShell.entry.Length-1);
        if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame){
            kit.Stroke('\r');
            if(activeShell.entry.Trim()=="exit"&&activeShell.report?.Remote!=true){activeShell.entry="";EndConsole();return;}
            bool solved=signal.Complete,located=signal.Located,linked=signal.Linked,confirmed=signal.BeaconConfirmed;
            activeShell.Submit();
            if((!solved&&signal.Complete)||(!located&&signal.Located)||(!linked&&signal.Linked)||(!confirmed&&signal.BeaconConfirmed))gear.PlayOneShot(lockTone,.23f);
        }
    }
    int consoleFrame;
    float deskView,lapView;
    Text deskText,lapText,fieldTitle,deskTitle;
    string lastDesk,lastLap;
    // The leaned collar extends in front of the standing camera origin.
    static readonly Vector3 DeskEye=new(-1.06f,2.09f,41.72f);
    float walkingClip,walkingFov;

    Text Display(Transform parent,Vector3 position,float width){
        if(!mono)mono=Resources.Load<Font>("DejaVuSansMono");
        var canvas=new GameObject("LCD",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode=RenderMode.WorldSpace;
        var rect=(RectTransform)canvas.transform;
        rect.SetParent(parent,false);rect.localPosition=position;
        rect.localScale=Vector3.one*(width/1024f);
        rect.sizeDelta=new Vector2(1024,576);
        Text Write(string name,float y,float h,int fontSize,string color){
            var t=new GameObject(name,typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            t.rectTransform.SetParent(rect,false);
            t.rectTransform.sizeDelta=new Vector2(956,h);
            t.rectTransform.anchoredPosition=new Vector2(0,y);
            t.font=mono;t.fontSize=fontSize;t.supportRichText=false;t.color=C(color);
            t.alignment=TextAnchor.UpperLeft;t.raycastTarget=false;
            return t;
        }
        if(parent==transform){
            var bg=canvas.gameObject.AddComponent<Image>();
            bg.color=C("020405");
            bg.raycastTarget=false;
            var bar=new GameObject("Title strip",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            bar.rectTransform.SetParent(rect,false);
            bar.rectTransform.sizeDelta=new Vector2(1024,52);
            bar.rectTransform.anchoredPosition=new Vector2(0,262);
            bar.color=C("202529");
            bar.raycastTarget=false;
            var title=Write("Terminal title",262,46,23,"D7DBDF");
            deskTitle=title;
            title.alignment=TextAnchor.MiddleLeft;
            title.text=">_  operator@security-01: ~                        AARANYA / LAN";
            return Write("Shell",-26,496,24,"F1F3F5");
        }
        fieldTitle=Write("Header",242,52,27,"80BDB9");
        return Write("Shell",-28,470,31,"A5F2CD");
    }
    string Format(ConsoleState state){
        int cols=state==deskShell?64:50;
        int visible=state==deskShell?15:11;
        var rows=new List<string>();
        void Wrap(string line){
            for(int i=0;i<line.Length;i+=cols)
                rows.Add(line.Substring(i,Mathf.Min(cols,line.Length-i)));
        }
        foreach(var line in state.lines)Wrap(line);
        Wrap(state.Prompt+state.entry+(Time.unscaledTime%1<.62f?"_":" "));
        int bottom=Mathf.Max(0,rows.Count-visible);
        state.scroll=Mathf.Clamp(state.scroll,0,bottom);
        return string.Join("\n",rows.GetRange(bottom-state.scroll,Mathf.Min(rows.Count,visible)));
    }
    void UpdateDisplays(){
        if(!deskText){
            deskText=Display(transform,new Vector3(-1.06f,1.91f,42.461f),.713f);
            kit.KeyLegends(mono);
        }
        if(!lapText&&kit.Screen)lapText=Display(kit.Screen,new Vector3(0,.106f,-.0068f),.333f);
        if(fieldTitle)fieldTitle.text=signal.Linked?"IRONCULT 03    /    FIELD UNIT           SITE ONLINE":"IRONCULT 03    /    FIELD UNIT               OFFLINE";
        deskTitle.text=signal.Remote?">_  shiftlead@archive: ~                      STAFF / SSH":">_  operator@security-01: ~                     AARANYA / LAN";
        deskText.transform.parent.gameObject.SetActive(powered);
        string value=Format(deskShell);
        if(lastDesk!=value)deskText.text=lastDesk=value;
        if(lapText){
            var lcd=lapText.transform.parent.gameObject;
            if(lcd.activeSelf!=kit.ScreenOpen)lcd.SetActive(kit.ScreenOpen);
            value=ending?Transmission():Format(laptopShell);
            if(lastLap!=value)lapText.text=lastLap=value;
        }
        deskView=Mathf.MoveTowards(deskView,activeShell==deskShell?1:0,Time.deltaTime*2.25f);
        lapView=Mathf.MoveTowards(lapView,activeShell==laptopShell?1:0,Time.deltaTime*3);
        float d=Mathf.SmoothStep(0,1,deskView),l=Mathf.SmoothStep(0,1,lapView);
        var home=player.transform.TransformPoint(new Vector3(0,1.64f+.018f*Mathf.Sin(step),0));
        if(d>0||l>0){
            cam.transform.position=Vector3.Lerp(home,DeskEye,d);
            cam.transform.rotation=Quaternion.Slerp(player.transform.rotation*Quaternion.Euler(Mathf.Lerp(pitch,22,l),0,0),Quaternion.Euler(25,0,0),d);
        }
        if(walkingClip==0){
            walkingClip=cam.nearClipPlane;
            walkingFov=cam.fieldOfView;
        }
        // Clip the chest and neck before the seated pose, keeping the wrists and keys.
        float seated=Mathf.SmoothStep(0,1,Mathf.Clamp01(d*3f));
        cam.nearClipPlane=Mathf.Lerp(walkingClip,.34f,seated);
        cam.fieldOfView=Mathf.Lerp(Mathf.Lerp(walkingFov,54,l),66,d);
        kit.TypePose(d,l);
    }
}
