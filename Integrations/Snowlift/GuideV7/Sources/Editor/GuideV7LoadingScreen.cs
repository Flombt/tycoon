using System;
using UnityEditor;
using UnityEngine;

namespace Snowlift
{
    internal static class GuideV7LoadingScreen
    {
        const string ArtPath = "Assets/Snowlift/Branding/LoadingScreen.png";

        [MenuItem("Snowlift Valley/Appliquer l’écran de chargement")]
        public static void Apply()
        {
            var art = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
            if (art == null || art.rect.width != 540 || art.rect.height != 960)
                throw new InvalidOperationException("Écran de chargement 540 × 960 absent ou mal importé : " + ArtPath);

            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
            PlayerSettings.SplashScreen.blurBackgroundImage = false;
            PlayerSettings.SplashScreen.overlayOpacity = 0f;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(237, 243, 251, 255);
            PlayerSettings.SplashScreen.background = art;
            PlayerSettings.SplashScreen.backgroundPortrait = art;
            // Une entrée vide donne le temps minimal du splash natif, sans logo superposé.
            PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2f) };
            AssetDatabase.SaveAssets();
            Debug.Log("SNOWLIFT_LOADING_SCREEN 540x960, écran natif avant Val des Pins");
        }

        public static void BuildWindows()
        {
            Apply();
            ValleyBuild.Windows();
        }
    }
}
