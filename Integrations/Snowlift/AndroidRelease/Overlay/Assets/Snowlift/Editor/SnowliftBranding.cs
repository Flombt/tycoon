using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Snowlift
{
    /// Assigns the original release identity; does not modify the scene or simulation.
    public static class SnowliftBranding
    {
        const string Root = "Assets/Snowlift/Branding/";

        static Texture2D Import(string filename, bool sprite = false)
        {
            string path = Root + filename;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing branding asset: " + path);
            importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (sprite) importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null) throw new InvalidOperationException("Branding import failed: " + path);
            return texture;
        }

        [MenuItem("Snowlift Valley/Android/Apply release branding")]
        public static void Apply()
        {
            var legacy = Import("IconLegacy.png");
            var background = Import("IconBackground.png");
            var foreground = Import("IconForeground.png");
            Import("SplashLogo.png", true);
            var logo = AssetDatabase.LoadAllAssetsAtPath(Root + "SplashLogo.png").OfType<Sprite>().SingleOrDefault();
            if (logo == null) throw new InvalidOperationException("Splash logo Sprite missing.");
            var target = NamedBuildTarget.Android;
            int adaptive = 0, single = 0;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(target))
            {
                var icons = PlayerSettings.GetPlatformIcons(target, kind);
                foreach (var icon in icons)
                {
                    var layers = new Texture2D[icon.maxLayerCount];
                    if (layers.Length == 0) continue;
                    if (layers.Length == 1) { layers[0] = legacy; single++; }
                    else
                    {
                        // Android adaptive slots use background followed by foreground.
                        layers[0] = background;
                        layers[1] = foreground;
                        for (int i = 2; i < icon.minLayerCount; i++) layers[i] = foreground;
                        adaptive++;
                    }
                    icon.SetTextures(layers);
                }
                PlayerSettings.SetPlatformIcons(target, kind, icons);
            }
            if (adaptive == 0 || single == 0)
                throw new InvalidOperationException("Android icon slots not found. Is Android Build Support installed?");
            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(22/255f, 61/255f, 89/255f);
            PlayerSettings.SplashScreen.overlayOpacity = 0f;
            PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2f, logo) };
            AssetDatabase.SaveAssets();
            Debug.Log("SNOWLIFT_BRANDING adaptive=" + adaptive + " single=" + single + " splash=original");
        }
    }
}