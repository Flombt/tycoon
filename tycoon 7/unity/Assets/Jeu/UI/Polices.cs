// La police de l'interface : l'arrondie de macOS, lue sur la machine (elle n'est pas copiée dans le jeu).
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace ClesEnMain
{
    public static class Polices
    {
        public static FontAsset ronde;
        const string FICHIER = "/System/Library/Fonts/Supplemental/Arial Rounded Bold.ttf", SECOURS = "/System/Library/Fonts/SFNSRounded.ttf";
        public static float GRAS = -.85f;
        static FontAsset Faire(string f) { try { if (!File.Exists(f)) return null; var a = FontAsset.CreateFontAsset(new Font(f), 90, 9, GlyphRenderMode.SDFAA, 1024, 1024); if (a == null || a.faceInfo.pointSize == 0) a = FontAsset.CreateFontAsset(f, 0, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024); if (a != null) a.name = Path.GetFileNameWithoutExtension(f); return a; } catch (System.Exception e) { Debug.Log("Police " + f + " : " + e.Message); return null; } }
        public static void Charger()
        {
            if (ronde != null) return; var secours = Faire(SECOURS) ?? Systeme("Helvetica Neue"); ronde = Faire(FICHIER) ?? Systeme("Arial Rounded MT Bold") ?? secours; if (ronde == null) return;
            // interligne du web : 1,25 fois le corps, texte centré dans sa ligne
            var i = ronde.faceInfo; float p = i.pointSize, haut = i.ascentLine, bas = i.descentLine, reste = (1.25f * p - (haut - bas)) / 2; i.lineHeight = 1.25f * p; i.ascentLine = haut + reste; i.descentLine = bas - reste; ronde.faceInfo = i;
            // Le style web demande la graisse 700 : le navigateur épaissit cette police, sans élargir les lettres. Hud.uss met tout en gras, et la force est réglée ici.
            ronde.boldStyleWeight = GRAS; ronde.boldStyleSpacing = 0; if (secours != null) { secours.boldStyleWeight = GRAS; secours.boldStyleSpacing = 0; }
            if (secours != null && secours != ronde) ronde.fallbackFontAssetTable = new List<FontAsset> { secours };
        }
        static FontAsset Systeme(string nom) { try { return FontAsset.CreateFontAsset(nom, "Regular", 90); } catch (System.Exception) { return null; } }
    }
}
