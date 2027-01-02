using UnityEditor;
using UnityEngine;

namespace MobileTycoon.Park
{
    // Files made by the workshop are imported the same way in every game.
    sealed class ParkImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            bool scenery = assetPath.StartsWith("Assets/Jeu/Paysage/");      // KIT_PAYSAGE exports straight to Unity axes
            if (!scenery && !assetPath.StartsWith("Assets/Jeu/Modeles/")) return;
            var m = (ModelImporter)assetImporter;
            m.bakeAxisConversion = scenery;
            m.globalScale = 1;
            m.useFileScale = true;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.animationType = ModelImporterAnimationType.None;
            m.importAnimation = m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;
            m.isReadable = true;
            m.preserveHierarchy = true;
            m.generateSecondaryUV = false;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Jeu/Textures/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            t.filterMode = FilterMode.Point;
            t.mipmapEnabled = false;
            t.npotScale = TextureImporterNPOTScale.None;
            t.wrapMode = TextureWrapMode.Clamp;
            t.textureCompression = TextureImporterCompression.Uncompressed;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Jeu/Sons/")) return;
            var a = (AudioImporter)assetImporter;
            a.forceToMono = false;
            var s = a.defaultSampleSettings;
            bool bed = assetPath.Contains("musique") || assetPath.Contains("ambiance") || assetPath.Contains("lieu-");
            s.loadType = bed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = bed ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.quality = .55f;
            a.defaultSampleSettings = s;
        }
    }
}
