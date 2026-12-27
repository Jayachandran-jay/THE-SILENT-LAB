#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheSilentLab.Editor
{
    public static class ArjunKValidationSetup
    {
        private const string FbxPath = "Assets/Models/Characters/Arjun_K/Arjun_K_Final.fbx";
        private const string ValidationScenePath = "Assets/Scenes/Validation_ArjunK.unity";

        [MenuItem("The Silent Lab/Validate Arjun K Character")]
        public static void ValidateCharacter()
        {
            var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[ArjunK] FBX not found at {FbxPath}");
                return;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(FbxPath);
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogWarning($"[ArjunK] Avatar check: valid={avatar != null && avatar.isValid}, human={avatar != null && avatar.isHuman}. Open Rig tab to verify bone mapping.");
            }
            else
            {
                Debug.Log("[ArjunK] Humanoid Avatar validated successfully.");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            if (prefab != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.name = "Arjun_K_Validation";
                instance.transform.position = Vector3.zero;
            }

            EditorSceneManager.SaveScene(scene, ValidationScenePath);
            Debug.Log($"[ArjunK] Created validation scene at {ValidationScenePath}");
        }
    }
}
#endif

