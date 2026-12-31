// Tout l'état d'une partie neuve, un champ par ligne : pour trouver lequel diffère quand une empreinte change.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Usine.Tests
{
    static class Etat
    {
        public static void Dump()
        {
            var g = new FactorySession(Site.Create(), null);
            void W(string p, object v)
            {
                if (v is JsonObject m) foreach (string k in m.Keys.OrderBy(k => k, StringComparer.Ordinal)) W(p + "." + k, m[k]);
                else if (v is List<object> l) for (int i = 0; i < l.Count; i++) W(p + "." + i, l[i]);
                else Console.WriteLine(p + " " + (v is double d ? d.ToString("R", System.Globalization.CultureInfo.InvariantCulture) : v is bool b ? b ? "true" : "false" : v ?? "null"));
            }
            W("", Json.Parse(g.Serialize()));
            Console.WriteLine(FormattableString.Invariant($"away {g.layout.Away.length}\nloop {g.layout.loop.length}"));
            for (int i = 0; i < 10; i++) for (int j = 0; j < 5; j++) Console.WriteLine(FormattableString.Invariant($"acc{i}.{j} {g.layout.Access(i, j).length}\nlv{i}.{j} {g.layout.Leave(i, j).length}"));
        }
    }
}
