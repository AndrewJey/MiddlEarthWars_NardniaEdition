using UnityEditor;
using UnityEngine;

namespace Middlearth.EditorTools
{
    /// <summary>Gives every painting the same import settings, so the art can be regenerated without manual steps.</summary>
    public sealed class ArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            var fighter = assetPath.Contains("/Resources/Fighters/");
            if (!fighter && !assetPath.Contains("/Resources/Forest/"))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = fighter;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = fighter ? FilterMode.Trilinear : FilterMode.Bilinear;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.npotScale = TextureImporterNPOTScale.None;
        }

        private void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Audio/"))
            {
                return;
            }

            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = settings;
        }
    }
}
