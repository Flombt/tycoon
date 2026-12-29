using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace MobileTycoon.Park.Qualite
{
    /// <summary>Rejoue le passage aux guichets sur une sauvegarde d’essai en mémoire.</summary>
    public static class RejeuParc
    {
        const int DureeMaximale = 40 * ParkSession.Hz;

        [Serializable]
        public sealed class Point
        {
            public int visiteur, guichet, destination;
            public long tick;
            public string phase;
            public float x, y, z;
        }

        [Serializable]
        public sealed class Resultat
        {
            public string signature;
            public uint graine;
            public int niveau, visitesAttendues, sortiesTerminees, ventes, ticks, guichetsCouverts;
            public long recettesBilletterie;
            public bool complet;
            public int[] guichets;
            public List<Point> transitions = new List<Point>();
            public List<string> ecarts = new List<string>();
        }

        sealed class Passage
        {
            public Phase? phase;
            public int slot = -1;
            public int ventes;
            public bool sortie, absent;
        }

        // L’état est dérivé des données du jeu. Tous les guichets sont attribués
        // par la simulation. Les véhicules sont différés pour isoler la file.
        static ParkState Etat(ParkSpec spec, int entree, int niveau, uint seed)
        {
            var porte = spec.facilities[entree];
            int nombre = porte.levels[niveau - 1].slots;
            var state = new ParkState
            {
                site = spec.id,
                coins = spec.startingCoins,
                zones = porte.zone + 1,
                seed = seed,
                nextCarAt = DureeMaximale + 1,
                nextVisitor = nombre,
                ticket = nombre,
                facilities = spec.facilities.Select(f => new FacilityState
                {
                    id = f.id,
                    level = f.zone <= porte.zone ? f.openLevel : 0
                }).ToArray()
            };
            state.facilities[entree].level = niveau;
            for (int i = 0; i < nombre; i++)
            {
                state.visitors.Add(new Visitor
                {
                    id = i + 1,
                    look = (int)((seed % 1000 + (uint)i) % 1000),
                    from = porte.door,
                    to = porte.door,
                    epoch = state.zones,
                    goal = entree,
                    phase = Phase.Queue,
                    along = i * ParkSession.Pitch,
                    ticket = i + 1,
                    wants = 2
                });
            }
            return state;
        }

        /// <summary>
        /// Exécute les pas réels de ParkSession. L’observateur consulte l’état
        /// au tick 0 puis après chaque pas et peut capturer le rendu de ParkCrowd.
        /// </summary>
        public static Resultat Jouer(ParkSpec spec, int entree, int niveau, uint seed, Action<ParkSession> observer)
        {
            if (spec == null)
                throw new ArgumentNullException(nameof(spec));
            if (seed == 0)
                throw new ArgumentOutOfRangeException(nameof(seed), "La graine de simulation doit être non nulle.");
            if ((uint)entree >= spec.facilities.Length || spec.facilities[entree].role != "entrance")
                throw new ArgumentException("Le scénario exige la billetterie du parc.", nameof(entree));
            var porte = spec.facilities[entree];
            if (niveau < 1 || niveau > porte.levels.Length)
                throw new ArgumentOutOfRangeException(nameof(niveau));
            var palier = porte.levels[niveau - 1];
            if (palier.places == null || palier.places.Length != palier.slots || palier.slots < 1)
                throw new ArgumentException("Les itinéraires de tous les guichets sont requis.", nameof(spec));

            var session = new ParkSession(spec, Etat(spec, entree, niveau, seed));
            if (session.Gate != entree || session.QueuePlaces(entree) < palier.slots)
                throw new InvalidOperationException("La file d’essai doit pouvoir contenir un visiteur par guichet.");
            var visiteurs = session.Visitors.ToArray();
            var suivis = visiteurs.ToDictionary(v => v.id, _ => new Passage());
            var guichets = new HashSet<int>();
            var resultat = new Resultat { niveau = niveau, graine = seed, visitesAttendues = visiteurs.Length };
            long tarif = session.Income(session.Fare(entree, niveau, session.State.facilities[entree].fare));
            using var flux = new MemoryStream();
            using var trace = new BinaryWriter(flux);

            session.Changed += e =>
            {
                if (e.Kind != ParkEventKind.Sale || e.Index != entree)
                    return;
                resultat.ventes++;
                resultat.recettesBilletterie += e.Coins;
                if (suivis.TryGetValue(e.Visitor, out var suivi))
                    suivi.ventes++;
                else
                    resultat.ecarts.Add($"Vente à un visiteur absent du scénario · {e.Visitor}");
                if (e.Coins != tarif)
                    resultat.ecarts.Add($"Tarif inattendu au tick {session.Tick} · {e.Coins} au lieu de {tarif}.");
            };

            void Relever()
            {
                trace.Write(session.Tick);
                trace.Write(session.State.seed);
                foreach (var v in visiteurs)
                {
                    var suivi = suivis[v.id];
                    if (suivi.sortie || suivi.absent)
                        continue;
                    if (!session.Visitors.Contains(v))
                    {
                        suivi.absent = true;
                        resultat.ecarts.Add($"Visiteur {v.id} disparu avant la sortie au tick {session.Tick}.");
                        continue;
                    }
                    bool enSortie = v.goal == entree && v.phase == Phase.Leave;
                    bool termine = suivi.phase == Phase.Leave && !enSortie;
                    var at = session.Where(v).At;
                    trace.Write(v.id);
                    trace.Write(v.goal);
                    trace.Write(v.slot);
                    trace.Write((int)v.phase);
                    trace.Write(at.x);
                    trace.Write(at.y);
                    trace.Write(at.z);
                    trace.Write(suivi.ventes);
                    if (v.goal == entree && v.slot >= 0)
                        suivi.slot = v.slot;
                    if (suivi.phase != v.phase || termine)
                    {
                        resultat.transitions.Add(new Point
                        {
                            tick = session.Tick, visiteur = v.id, guichet = suivi.slot + 1,
                            destination = v.goal, phase = v.phase.ToString(), x = at.x, y = at.y, z = at.z
                        });
                    }
                    if (termine && v.paid)
                    {
                        suivi.sortie = true;
                        if (suivi.slot >= 0)
                            guichets.Add(suivi.slot + 1);
                        resultat.sortiesTerminees++;
                    }
                    suivi.phase = v.phase;
                }
                observer?.Invoke(session);
            }

            Relever();
            while (session.Tick < DureeMaximale && resultat.sortiesTerminees < visiteurs.Length && resultat.ecarts.Count == 0)
            {
                session.Step();
                Relever();
            }

            resultat.ticks = (int)session.Tick;
            resultat.guichets = guichets.OrderBy(g => g).ToArray();
            resultat.guichetsCouverts = resultat.guichets.Length;
            foreach (var v in visiteurs)
            {
                var suivi = suivis[v.id];
                if (!suivi.sortie || suivi.ventes != 1)
                    resultat.ecarts.Add($"Visiteur {v.id} · ventes {suivi.ventes}, sortie {suivi.sortie}, dernière phase {suivi.phase}.");
            }
            if (resultat.guichetsCouverts != palier.slots)
                resultat.ecarts.Add($"Guichets exercés · {resultat.guichetsCouverts} sur {palier.slots}.");
            if (session.State.facilities[entree].served != resultat.ventes ||
                session.Active(entree) != 0 || session.Reserved(entree) != 0)
                resultat.ecarts.Add("Le compteur de ventes ou les réservations ne concordent pas après la sortie.");
            resultat.complet = resultat.ecarts.Count == 0;
            trace.Write(resultat.recettesBilletterie);
            trace.Write(resultat.ventes);
            trace.Flush();
            using var sha = SHA256.Create();
            resultat.signature = BitConverter.ToString(sha.ComputeHash(flux.ToArray())).Replace("-", "").ToLowerInvariant();
            return resultat;
        }
    }
}
