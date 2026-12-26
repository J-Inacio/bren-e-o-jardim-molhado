using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

// One texture lets the GPU draw many sprites per call. The vignette stays out because it is smoothed and the
// atlas uses Point.
public static class AtlasSetup
{
    const string AtlasPath = "Assets/_Project/Sprites/Jogo.spriteatlasv2";
    static readonly string[] Packables = { "Assets/_Project/Sprites/Arte", "Assets/_Project/Sprites/quadrado.png" };

    public static void Ensure()
    {
        if (EditorSettings.spritePackerMode == SpritePackerMode.Disabled)
            Debug.LogError("Atlas: o Sprite Packer está desligado em Project Settings > Editor; o atlas não será usado.");
        if (AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath) != null) return;

        var items = new Object[Packables.Length];
        for (int i = 0; i < items.Length; i++)
        {
            items[i] = AssetDatabase.LoadMainAssetAtPath(Packables[i]);
            if (items[i] == null) { Debug.LogError($"Atlas: não achei {Packables[i]}."); return; }
        }
        var asset = new SpriteAtlasAsset();
        asset.Add(items);
        SpriteAtlasAsset.Save(asset, AtlasPath);
        AssetDatabase.ImportAsset(AtlasPath);

        var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(AtlasPath);
        SpriteAtlasTextureSettings texture = importer.textureSettings;
        texture.filterMode = FilterMode.Point;
        texture.generateMipMaps = false;
        texture.readable = false;
        importer.textureSettings = texture;

        SpriteAtlasPackingSettings packing = importer.packingSettings;
        packing.padding = 4;
        packing.enableRotation = false;        // The HUD does not support rotated sprites.
        packing.enableTightPacking = false;    // Tiled blocks need the full rectangle.
        importer.packingSettings = packing;

        TextureImporterPlatformSettings platform = importer.GetPlatformSettings("DefaultTexturePlatform");
        platform.maxTextureSize = 2048;
        platform.textureCompression = TextureImporterCompression.Uncompressed;   // Compression would smear the pixel art.
        importer.SetPlatformSettings(platform);

        importer.includeInBuild = true;
        importer.SaveAndReimport();
        Debug.Log($"Atlas criado: {AtlasPath}");
    }
}
