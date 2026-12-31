// Généré par « dotnet run --project Tests -- prices ». Corriger la source (Config/Site.cs ou Tests/Economy.cs), jamais ce fichier.
// Défauts restants : aucun
namespace Trone
{
    public static class Prices
    {
        public static readonly Prix Table = new Prix
        {
            depart = 60,
            ateliers = new[]
            {
                new PrixAtelier { niveaux = new double[] { 0, 30, 190, 600, 3200 }, vitesse = new double[] { 16, 55, 65, 1900 }, tarif = new double[] { 30, 230, 1000, 3800 } }, // moulage
                new PrixAtelier { niveaux = new double[] { 25, 50, 190, 1200, 3600 }, vitesse = new double[] { 10, 100, 750, 2400 }, tarif = new double[] { 35, 220, 850, 3000 } }, // emaillage
                new PrixAtelier { niveaux = new double[] { 0, 40, 200, 1500, 3400 }, vitesse = new double[] { 14, 200, 900, 1800 }, tarif = new double[] { 20, 65, 1100, 3200 } }, // four
                new PrixAtelier { niveaux = new double[] { 190, 410, 2900, 8500, 18000 }, vitesse = new double[] { 900, 1300, 6500, 13000 }, tarif = new double[] { 330, 2900, 7000, 16000 } }, // chasse
                new PrixAtelier { niveaux = new double[] { 150, 1500, 4000, 10000, 18000 }, vitesse = new double[] { 800, 2600, 6000, 14000 }, tarif = new double[] { 1100, 3500, 6000, 15000 } }, // decor
                new PrixAtelier { niveaux = new double[] { 4600, 9000, 17000, 25000, 32000 }, vitesse = new double[] { 5500, 15000, 24000, 29000 }, tarif = new double[] { 6000, 16000, 24000, 31000 } }, // jets
                new PrixAtelier { niveaux = new double[] { 4000, 10000, 19000, 25000, 34000 }, vitesse = new double[] { 6000, 16000, 23000, 30000 }, tarif = new double[] { 6500, 17000, 24000, 31000 } }, // dorure
                new PrixAtelier { niveaux = new double[] { 4000, 9500, 19000, 26000, 35000 }, vitesse = new double[] { 5500, 15000, 24000, 30000 }, tarif = new double[] { 7000, 16000, 25000, 32000 } }, // royal
                new PrixAtelier { niveaux = new double[] { 200, 1700, 4100, 7000, 21000 }, vitesse = new double[] { 850, 2800, 7000, 16000 }, tarif = new double[] { 1100, 3100, 7000, 17000 } }, // essai
                new PrixAtelier { niveaux = new double[] { 550, 1700, 4300, 5500, 22000 }, vitesse = new double[] { 900, 2700, 3200, 16000 }, tarif = new double[] { 1200, 2400, 8500, 17000 } }, // papier
                new PrixAtelier { niveaux = new double[] { 30, 90, 320, 1500, 4300 }, vitesse = new double[] { 30, 140, 750, 2800 }, tarif = new double[] { 55, 360, 1200, 3700 } }, // abattants
                new PrixAtelier { niveaux = new double[] { 16, 90, 340, 1800, 5000 }, vitesse = new double[] { 70, 170, 1000, 3000 }, tarif = new double[] { 55, 260, 1600, 2800 } }, // emballage
                new PrixAtelier { niveaux = new double[] { 0, 90, 370, 1500, 1800 }, vitesse = new double[] { 19, 160, 850, 1100 }, tarif = new double[] { 75, 300, 950, 3400 } }, // expedition
            },
            quai = new double[] { 0, 50, 260, 390, 1200, 2100, 2500, 3000, 12000, 23000 },
            zones = new double[] { 0, 210, 2500 },
            objectifs = new double[] { 16, 18, 80, 85, 85, 120, 140, 460, 490, 600, 460, 460, 1700, 5000 },
        };
    }
}
