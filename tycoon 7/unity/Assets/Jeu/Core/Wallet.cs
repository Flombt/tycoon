// Joyaux, cadeau quotidien, retours d'absence et visites spéciales. Port de js/core/wallet.js.
// Aucun achat réel ni publicité : les joyaux se gagnent en jouant.
using System;
using System.IO;

namespace ClesEnMain
{
    public sealed class Echange { public int minutes; public double joyaux; }
    public sealed class Couleur { public string id, nom, teinte; public double joyaux; }

    public static class Wallet
    {
        public const double BIENVENUE = 10, CADEAU = 5, JEU = 300, SEJOUR = 75, INTERVALLE = 420;
        public const int GROUPE = 10;
        public static readonly Echange[] ECHANGES = { new Echange { minutes = 10, joyaux = 25 }, new Echange { minutes = 30, joyaux = 70 }, new Echange { minutes = 60, joyaux = 125 } };
        public static readonly Couleur[] COULEURS =
        {
            new Couleur { id = "corail", nom = "Corail", teinte = "#e8503a", joyaux = 0 }, new Couleur { id = "canard", nom = "Canard", teinte = "#0f8b8d", joyaux = 15 },
            new Couleur { id = "safran", nom = "Safran", teinte = "#e9a11b", joyaux = 15 }, new Couleur { id = "prune", nom = "Prune", teinte = "#7b3fa0", joyaux = 25 },
            new Couleur { id = "nuit", nom = "Bleu nuit", teinte = "#27488f", joyaux = 25 }, new Couleur { id = "sapin", nom = "Sapin", teinte = "#2c7a4b", joyaux = 40 }
        };

        public static void Valider(Portefeuille p)
        {
            bool Faux(double v) => double.IsNaN(v) || double.IsInfinity(v) || v < 0;
            if (p == null || Faux(p.joyaux) || Faux(p.actif) || Faux(p.jour) || Faux(p.cadeau) || Faux(p.horloge) || Faux(p.teleA) || Faux(p.carA) || Faux(p.prime) || Faux(p.montree) ||
                Faux(p.@base) || Faux(p.absence) || Faux(p.ticket) || Faux(p.typique) || p.actif > JEU || p.cadeau > p.jour ||
                !p.couleurs.Contains(p.couleur) || p.offre != "" && p.offre != "tele" && p.offre != "car") throw new InvalidDataException("Portefeuille incohérent");
        }
        // Le temps UTC ne recule jamais ; une partie en pause ne compte pas.
        public static void Seconde(Portefeuille p, double utc)
        {
            double jour = Math.Floor(utc / 86400);
            if (jour > p.jour) { p.jour = jour; p.actif = 0; }
            if (p.cadeau < p.jour && p.actif < JEU) p.actif++;
        }
        public static bool CadeauPret(Portefeuille p) => p.jour > p.cadeau && p.actif >= JEU;
        public static bool PrendreCadeau(Portefeuille p)
        {
            if (!CadeauPret(p)) return false;
            p.cadeau = p.jour; p.joyaux += CADEAU;
            return true;
        }
        public static void Echantillon(Portefeuille p, double observe, double plancher)
        {
            double a = Math.Max(p.typique, plancher), c = Math.Max(observe, plancher);
            p.typique = a + (c - a) / 5;
        }
        public static double Minute(Portefeuille p, double observe, double plancher) => Math.Min(Math.Max(observe, plancher), Math.Max(plancher, p.typique));
        public static void Retour(Portefeuille p, double gain, double secondes)
        {
            if (gain <= p.@base || secondes < 1800) return;
            p.ticket++; p.@base = gain; p.absence = secondes;
        }
        public static double PrixDouble(Portefeuille p) => p.@base != 0 ? Math.Max(5, Math.Min(20, Math.Ceiling(p.absence / 720) * 2)) : 0;
        public static double PrixTriple(Portefeuille p) => p.@base != 0 ? Math.Max(15, Math.Min(50, Math.Ceiling(p.absence / 720) * 5)) : 0;
        // Cette horloge n'avance que sur une carte dégagée : une fiche ouverte ne fait pas expirer une offre.
        public static string Carte(Portefeuille p, double parMinute, bool carLibre)
        {
            if (p.discret) return "";
            p.horloge++;
            if (p.offre != "") { if (p.horloge - p.montree >= SEJOUR) { Refermer(p); return "fin"; } return ""; }
            if (p.@base != 0) return "";
            if (p.horloge >= p.teleA && parMinute > 0) { p.offre = "tele"; p.prime = Js.Arrondi(parMinute * 1.5); }
            else if (p.horloge >= p.carA && carLibre) p.offre = "car";
            if (p.offre == "") return "";
            p.montree = p.horloge;
            return "debut";
        }
        public static void Refermer(Portefeuille p)
        {
            if (p.offre == "") return;
            if (p.offre == "tele") p.teleA = p.horloge + INTERVALLE; else p.carA = p.horloge + INTERVALLE;
            p.teleA = Math.Max(p.teleA, p.horloge + 90); p.carA = Math.Max(p.carA, p.horloge + 90);
            p.offre = ""; p.prime = 0;
        }
    }
}
