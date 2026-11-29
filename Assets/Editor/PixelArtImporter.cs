using UnityEditor;
using UnityEngine;

/// <summary>
/// Garante a importacao correta das imagens, mesmo que os arquivos .meta
/// sejam apagados ou regenerados:
///  - Resources/Sprites: Sprite, filtro Point (pixel art nitido), sem
///    compressao, sem mipmaps, 48 pixels por unidade;
///  - Resources/Backgrounds: Sprite, filtro Bilinear (fotos), sem compressao.
/// </summary>
public class PixelArtImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        var importer = (TextureImporter)assetImporter;
        string path = assetPath.Replace('\\', '/');

        if (path.Contains("/Resources/Sprites/"))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            // sprites suaves (sombras, luzes, vinheta) usam filtro bilinear
            importer.filterMode = path.Contains("/Sprites/Soft/") ? FilterMode.Bilinear : FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = 48f;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            int i = path.IndexOf("/Resources/Sprites/") + "/Resources/Sprites/".Length;
            string rel = path.Substring(i, path.Length - i - System.IO.Path.GetExtension(path).Length);
            bool bottom = Art.UsesBottomPivot(rel);
            settings.spriteAlignment = bottom ? (int)SpriteAlignment.BottomCenter : (int)SpriteAlignment.Center;
            settings.spritePivot = bottom ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
        else if (path.Contains("/Resources/Backgrounds/"))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.spritePixelsPerUnit = 100f;
        }
    }
}
