using UnityEditor;
using UnityEditor.SceneManagement;

internal static class PlayAaranya
{
    [MenuItem("The Silent Lab/Play Aaranya Courtyard")]
    static void Launch()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EditorSceneManager.OpenScene("Assets/Scenes/Aaranya.unity");
        EditorApplication.EnterPlaymode();
    }
}

// Resolve missing bindings on the build copy too, without saving over the open scene.
internal sealed class AaranyaBuildBindings : UnityEditor.Build.IProcessSceneWithReport
{
    public int callbackOrder => 0;
    public void OnProcessScene(UnityEngine.SceneManagement.Scene scene, UnityEditor.Build.Reporting.BuildReport report)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var courtyard in root.GetComponentsInChildren<Courtyard>(true))
                courtyard.ResolveInvestigator();
    }
}
