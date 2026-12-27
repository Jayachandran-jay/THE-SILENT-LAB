using UnityEditor;
using UnityEngine;

// Shape the bind mesh at import. Keep all weights, facial blend shapes and animation paths.
sealed class ArjunPortrait : AssetPostprocessor
{
    public override uint GetVersion() => 1;
    void OnPostprocessModel(GameObject root)
    {
        if(assetPath!="Assets/Models/Characters/Arjun_K/Arjun_K_Final.fbx")return;
        foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
            string part=r.name;
            if(part!="Body3" && part!="Hair" && part!="Arjun_Glasses")continue;
            var mesh=r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
            if(!mesh)continue;
            var pts=mesh.vertices;
            var uv=mesh.uv;
            var bounds=mesh.bounds;
            // Body and hair are tallest vertically. Spectacles are thinnest vertically.
            int up=(bounds.size.y>bounds.size.z) != (part=="Arjun_Glasses") ? 1 : 2;
            for(int i=0;i<pts.Length;i++){
                var p=pts[i];
                float h=Mathf.InverseLerp(bounds.min[up],bounds.max[up],p[up]);
                if(part=="Body3"){
                    // Head occupies UDIM 1001. Sample plain skin on covered torso and limbs.
                    if(uv[i].x>=1f)uv[i]=new Vector2(.51f,.73f);
                    float jaw=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.725f,.775f,h))*
                              Mathf.SmoothStep(1,0,Mathf.InverseLerp(.775f,.87f,h));
                    p.x*=1-.105f*jaw;
                    p[up]-=bounds.size[up]*.004f*jaw;
                }else if(part=="Arjun_Glasses"){
                    p[up]=bounds.center[up]+1.39f*(p[up]-bounds.center[up]);
                }else{
                    float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.60f,1,h));
                    p[up]+=bounds.size[up]*lift*(.072f+.025f*Mathf.Sin(12*p.x/bounds.size.x));
                    p.x*=.95f;
                }
                pts[i]=p;
            }
            mesh.vertices=pts;
            if(part=="Body3")mesh.uv=uv;
            mesh.RecalculateBounds();
        }
    }
}
