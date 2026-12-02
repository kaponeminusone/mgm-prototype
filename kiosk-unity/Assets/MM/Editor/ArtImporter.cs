#if UNITY_EDITOR
using UnityEditor;

namespace MM.EditorTools
{
    /// <summary>Todo PNG dentro de Resources/Art se importa como sprite con transparencia y sin mipmaps.</summary>
    public class ArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Art/") && !assetPath.Contains("/Resources/Paper/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.spritePixelsPerUnit = 100;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        }
    }
}
#endif
