#if UNITY_EDITOR
using UnityEditor;
namespace UnityEngine.UI
{
    public static class AssetPreviewKey
    {
        public static T Load<T>(string key) where T : Object
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (typeof(T) == typeof(Sprite))
                return AssetDatabase.LoadAssetAtPath<T>("Assets/Atlas/" + key + ".png");
            return Resources.Load<T>(key);
        }

        public static string Resolve(Object asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            if (asset is Sprite && path.StartsWith("Assets/Atlas/") && path.EndsWith(".png"))
                return path.Substring(13, path.Length - 17);
            int start = path.LastIndexOf("/Resources/", System.StringComparison.Ordinal);
            if (asset is Texture && start >= 0)
                return path.Substring(start + 11, path.LastIndexOf('.') - start - 11);
            return null;
        }
    }
}
#endif
