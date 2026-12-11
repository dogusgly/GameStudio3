using UnityEditor;
using UnityEngine;

// Sprites dropped into Assets/Resources/ReefWalls are imported as readable, uncompressed, smooth sprites.
// "Readable" lets the game build collision boxes from each sprite's silhouette (SpriteShapeCollider).
public class ReefSpriteImporter : AssetPostprocessor
{
    public const string Folder = "Assets/Resources/ReefWalls/";
    public const string BossFolder = "Assets/Resources/BossArena/"; // Level 1 boss fight seabed
    public const string ExitFolder = "Assets/Resources/ExitPassage/"; // Level 1 -> 2 passage
    public const float PixelsPerUnit = 100f;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder) && !assetPath.StartsWith(BossFolder) && !assetPath.StartsWith(ExitFolder)) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.isReadable = true;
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
