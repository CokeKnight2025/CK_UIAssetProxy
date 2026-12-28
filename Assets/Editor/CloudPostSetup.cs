using System;
using System.IO;
using System.Linq;
using UnityEditor;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal static class CloudPostSetup
{
    public static void Initialize()
    {
        foreach (var name in new[] { "com.ck.uiassetproxy" })
        {
            var pkg = PackageInfo.GetAllRegisteredPackages().Single(p => p.name == name);
            Debug.Log($"[CloudPost] {pkg.name} {pkg.version} ({pkg.source})");
        }
        foreach (var name in new[] { "CK.UIAssetProxy.Runtime", "CK.UIAssetProxy.Editor" })
        {
            if (!AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == name))
                throw new InvalidOperationException("Missing assembly " + name);
        }
        const string path = "Assets/Scenes/CloudPost.unity";
        if (!File.Exists(path))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 0, -10);
            camera.GetComponent<Camera>().orthographic = true;
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException(path);
            if (EditorBuildSettings.scenes.Length == 0)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            PlayerSettings.productName = "CK_UIAssetProxy";
            PlayerSettings.companyName = "CK";
            AssetDatabase.SaveAssets();
        }
        Debug.Log("[CloudPost] Setup verified");
    }
}
