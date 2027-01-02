// Barème calculé par Tests (« prices »). Quatre prix relevés le 1er janvier 2027 pour qu'un achat vaille toujours au moins deux clients :
// Moteurs (équipe 15 → 25), Showroom (niveau 2 : 16 → 25, équipe 12 → 25, qualité 17 → 30).
using System.Collections.Generic;

namespace Usine
{
    public sealed class PriceRow { public long[] levels, speed, fare; }
    public sealed class PriceSheet { public long start; public long[] zones, parking, goals; public Dictionary<string, PriceRow> facilities; }

    public static class Prices
    {
        public static readonly PriceSheet Sheet = new PriceSheet
        {
            start = 60,
            zones = new long[] { 0, 180, 700, 3200, 10000 },
            parking = new long[] { 0, 50, 95, 600, 1200, 2100, 5500, 9000, 15000, 23000 },
            goals = new long[] { 10, 10, 40, 40, 60, 60, 220, 220, 340, 340, 900, 1100, 2700, 2400, 3600, 3500 },
            facilities = new Dictionary<string, PriceRow>
            {
                ["chassis"] = new PriceRow { levels = new long[] { 0, 13, 75, 270, 700 }, speed = new long[] { 40, 65, 100, 500 }, fare = new long[] { 30, 85, 270, 750 } },
                ["moteurs"] = new PriceRow { levels = new long[] { 25, 30, 110, 310, 700 }, speed = new long[] { 25, 55, 140, 600 }, fare = new long[] { 25, 55, 230, 500 } },
                ["carrosserie"] = new PriceRow { levels = new long[] { 45, 470, 850, 1700, 3200 }, speed = new long[] { 220, 550, 1600, 3000 }, fare = new long[] { 280, 650, 1500, 3200 } },
                ["peinture"] = new PriceRow { levels = new long[] { 150, 330, 850, 1600, 3300 }, speed = new long[] { 170, 600, 1500, 3000 }, fare = new long[] { 230, 600, 1800, 3400 } },
                ["habitacle"] = new PriceRow { levels = new long[] { 850, 1600, 3300, 6500, 11000 }, speed = new long[] { 1800, 3100, 6000, 8000 }, fare = new long[] { 1500, 2800, 6500, 9500 } },
                ["vitrages"] = new PriceRow { levels = new long[] { 750, 1900, 3300, 6500, 11000 }, speed = new long[] { 1800, 4000, 5500, 8500 }, fare = new long[] { 1700, 3100, 6000, 9500 } },
                ["electronique"] = new PriceRow { levels = new long[] { 3700, 7000, 11000, 16000, 26000 }, speed = new long[] { 7500, 9000, 12000, 25000 }, fare = new long[] { 6500, 10000, 16000, 24000 } },
                ["controle"] = new PriceRow { levels = new long[] { 4200, 7000, 12000, 17000, 25000 }, speed = new long[] { 6500, 9000, 13000, 24000 }, fare = new long[] { 6500, 10000, 15000, 23000 } },
                ["soufflerie"] = new PriceRow { levels = new long[] { 12000, 16000, 27000, 35000, 44000 }, speed = new long[] { 15000, 22000, 29000, 40000 }, fare = new long[] { 15000, 25000, 35000, 46000 } },
                ["circuit"] = new PriceRow { levels = new long[] { 15000, 18000, 28000, 37000, 45000 }, speed = new long[] { 13000, 22000, 33000, 44000 }, fare = new long[] { 16000, 24000, 35000, 43000 } },
                ["showroom"] = new PriceRow { levels = new long[] { 0, 25, 130, 650, 1700 }, speed = new long[] { 25, 130, 280, 550 }, fare = new long[] { 30, 50, 360, 650 } },
            }
        };
    }
}
