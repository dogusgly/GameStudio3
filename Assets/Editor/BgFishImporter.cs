using UnityEditor;
using UnityEngine;

// Frames dropped into Assets/Resources/BGFish are imported as smooth, uncompressed sprites (pivot centre).
public class BgFishImporter : AssetPostprocessor
{
    public const string Folder = "Assets/Resources/BG"; // BGFish, BGBlueFish, BGShark
    public const float PixelsPerUnit = 160f; // A frame is 160 px wide, so 1 unit at scale 1

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);
    }
}
