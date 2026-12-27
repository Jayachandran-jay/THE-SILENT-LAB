using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public sealed partial class Courtyard
{
    readonly FirstSignal signal=new();
    bool reading;
    float readBlend, savedTorch;
    V readStart;
    Q readRotation;
    Transform record;
    Material recordPaper;
    static readonly V Folder=new(-1.78f,1.582f,42.50f);
    static readonly Q Flat=Q.Euler(0,-4,0)*Q.Euler(90,0,0);
    void PlaceSheet(){
        var page=GameObject.CreatePrimitive(PrimitiveType.Quad);
        page.name="Maintenance record 03-17";
        page.GetComponent<Collider>().enabled=false;
        record=page.transform;
        record.SetParent(transform,false);
        record.localScale=new V(.284f,.379f,1);
        record.SetPositionAndRotation(Folder,Flat);
        var map=Resources.Load<Texture2D>("MaintenanceRecord");
        recordPaper=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        recordPaper.SetTexture("_BaseMap",map);
        recordPaper.SetFloat("_Smoothness",.05f);
        recordPaper.EnableKeyword("_EMISSION");
        recordPaper.SetTexture("_EmissionMap",map);
        recordPaper.SetColor("_EmissionColor",Color.white*.18f);
        page.GetComponent<Renderer>().sharedMaterial=recordPaper;
        // A replacement handover slip sits on the printed sheet in desk space.
        var slip=new GameObject("Shift correction",typeof(RectTransform),typeof(Canvas),typeof(Image));
        slip.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        var rect=(RectTransform)slip.transform;
        rect.SetParent(transform,false);
        rect.SetPositionAndRotation(Folder+Flat*new V(0,-.077f,-.001f),Flat);
        rect.localScale=V.one*.000315f;
        rect.sizeDelta=new Vector2(812,244);
        slip.GetComponent<Image>().color=C("CBB988");
        var note=new GameObject("Handover",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
        note.rectTransform.SetParent(rect,false);
        note.rectTransform.sizeDelta=new Vector2(752,202);
        note.font=Resources.Load<Font>("DejaVuSansMono");
        note.fontSize=30;
        note.color=C("233531");
        note.alignment=TextAnchor.MiddleLeft;
        note.text="SECURITY-01   /   INTERNAL ONLY\n03:01  Cameras offline.\nArchive staff ID: shiftlead\nDesk key on file. Check night logs.";
    }
    void ReadSheet(bool value){
        reading=value;
        gear.PlayOneShot(switchClick,.13f);
        if(value){
            readStart=cam.transform.position;
            readRotation=cam.transform.rotation;
            savedTorch=torch.intensity;
        }
    }
    void LeanOverSheet(){
        if(!record||(!reading&&readBlend<=0))return;
        readBlend=Mathf.MoveTowards(readBlend,reading?1:0,Time.unscaledDeltaTime*1.6f);
        float t=Mathf.SmoothStep(0,1,readBlend);
        // Keep the sheet on its folder. Move forward before dipping toward the desk.
        V eye=Folder+new V(.018f,.51f,-.16f);
        V aim=Folder+V.forward*.017f;
        cam.transform.position=V.Lerp(readStart,eye,t)+V.up*(.085f*Mathf.Sin(t*Mathf.PI));
        cam.transform.rotation=Q.Slerp(readRotation,Q.LookRotation(aim-eye,V.forward),t);
        float fov=2*Mathf.Rad2Deg*Mathf.Atan(.25f*Mathf.Max(1,.74f/cam.aspect)/V.Distance(eye,aim));
        cam.fieldOfView=Mathf.Lerp(walkingFov,fov,t);
        cam.nearClipPlane=Mathf.Lerp(walkingClip,.24f,t);
        torch.intensity=savedTorch*Mathf.Clamp01(1-3*t);
        recordPaper.SetColor("_EmissionColor",Color.white*Mathf.Lerp(.18f,.55f,t));
        kit.LeanToRead(t,pitch);
        if(reading&&readBlend>=1&&!signal.Read)signal.Inspect();
    }
}
