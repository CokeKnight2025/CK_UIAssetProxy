using CK.DynamicAtlas.Editor;
using CK.UIAssetProxy.Atlas;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;

internal sealed class CloudPostCargo : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        bool skin = assetPath.StartsWith(CloudPostSkin.Root);
        if ((!skin && !assetPath.StartsWith("Assets/Atlas/post")) || !assetPath.EndsWith(".png")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        var sprite = new TextureImporterSettings();
        importer.ReadTextureSettings(sprite);
        sprite.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(sprite);
        if (skin && importer.importSettingsMissing)
            importer.spriteBorder = Vector4.one * CloudPostSkin.Edge;
        importer.mipmapEnabled = false;
        importer.isReadable = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        foreach (string platform in new[] { "Standalone", "Android", "iPhone" })
        {
            var settings = importer.GetPlatformTextureSettings(platform);
            settings.overridden = true;
            settings.format = platform == "Standalone" ? TextureImporterFormat.DXT5 : TextureImporterFormat.ASTC_4x4;
            importer.SetPlatformTextureSettings(settings);
        }
    }

    [MenuItem("Tools/CK/Cloud Post/Build cargo")]
    public static void Build()
    {
        var entries = new List<SpriteMetadata.Item>();
        foreach (var path in Directory.GetFiles("Assets/Atlas", "*.png", SearchOption.AllDirectories))
        {
            string source = path.Replace('\\', '/');
            var importer = AssetImporter.GetAtPath(source) as TextureImporter;
            if (importer == null || importer.spriteImportMode != SpriteImportMode.Single) continue;
            string key = source.Substring("Assets/Atlas/".Length,source.Length-"Assets/Atlas/".Length-4);
            if (importer.spriteBorder == Vector4.zero && !key.StartsWith("skin/") &&
                importer.spritePivot == new Vector2(.5f,.5f) && importer.spritePixelsPerUnit == 100) continue;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(source);
            if (!sprite || (key.StartsWith("skin/") && sprite.border == Vector4.zero))
                throw new InvalidDataException("Missing Sprite or UI border: " + source);
            entries.Add(new SpriteMetadata.Item {
                key = key, border = sprite.border, pixelsPerUnit = sprite.pixelsPerUnit,
                pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height)
            });
        }
        entries.Sort((a,b) => string.CompareOrdinal(a.key,b.key));
        if (!CloudPostSkin.Names.All(name => entries.Exists(item => item.key == "skin/" + name)))
            throw new InvalidDataException("Use Regenerate UI skin and build cargo first.");
        if (!AtlasDataCompression.Execute(Path.GetFullPath("Assets/Atlas"), "Atlas"))
            throw new System.InvalidOperationException(AtlasDataCompression.LastError);
        const string file = "Assets/Resources/CKSpriteMetadata.json";
        File.WriteAllText(file, JsonUtility.ToJson(new SpriteMetadata { items = entries.ToArray() },true));
        AssetDatabase.ImportAsset(file);
        Debug.Log("[CloudPost] Cargo built");
    }
}
