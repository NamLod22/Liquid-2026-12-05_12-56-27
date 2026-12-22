using UnityEditor;
using UnityEngine;

namespace LiquidSort.Editor
{
    /// <summary>
    /// Automatically configures Sprite import settings for Booster icons and Freeze VFX
    /// inside Assets/Resources/Boosters/ per Booster_Prompts_And_Asset_Guide.md.
    /// </summary>
    public class BoosterSpriteImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace("\\", "/").StartsWith("Assets/Resources/Boosters/"))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;

            if (assetPath.Contains("vfx_freeze_timer_bar_v2"))
            {
                importer.maxTextureSize = 1024;
                // 9-slice border for clean horizontal stretching (L, B, R, T)
                importer.spriteBorder = new Vector4(64f, 44f, 64f, 44f);
            }
            else if (assetPath.Contains("vfx_"))
            {
                importer.maxTextureSize = 1024;
            }
            else
            {
                importer.maxTextureSize = 512;
            }
        }
    }
}
