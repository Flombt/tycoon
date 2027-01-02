#if UNITY_EDITOR || PARK_REVIEW
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace MobileTycoon.Park
{
    // Plays the real game with a throwaway save, with real pointer events, and writes what
    // it measured. Nothing is reported as checked unless the check ran.
    public sealed partial class ParkReview : MonoBehaviour
    {
        [Serializable] sealed class Report { public List<string> verifie = new List<string>(), defauts = new List<string>(); public List<Measure> mesures = new List<Measure>(); public bool termine, masquee, premiereMinute, integrale; public PurchaseReview achat; }
        [Serializable] sealed class Measure { public string nom; public float valeur; }
        [Serializable] sealed class PurchaseReview
        {
            public string lieu, action;
            public long prix, avant, apres, apresEffet;
            public int niveauAvant, niveauApres;
            public float secondes;
            public bool verifie;
        }

        readonly Report report = new Report();
        ParkGame game;
        string folder;
        Mouse mouse;
        ParkHud Hud => game.Hud;

        public void Begin(ParkGame game, string folder)
        {
            this.game = game;
            this.folder = folder;
            Directory.CreateDirectory(folder);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-park-save") < 0) { Fault("La revue exige -park-save, pour ne jamais toucher une vraie partie."); Finish(); return; }
            Application.logMessageReceived += Log;
            foreach (var d in InputSystem.devices.ToArray()) if (d is Mouse || d is Pointer) InputSystem.DisableDevice(d);   // the real mouse stays out of the test
            mouse = InputSystem.AddDevice<Mouse>("Epreuve");
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;     // the review runs behind other windows
            game.UnderReview = true;
            if (AudioListener.volume > .15f) Fault("Le son de l’essai est trop fort.");
            StartCoroutine(Guard(Run()));
        }

        // Unity drops the presses of a hidden window: the run is then void, not faulty, and starts again.
        void OnApplicationFocus(bool focused) { if (!Application.isBatchMode && !focused && !report.termine) report.masquee = true; }

        bool expectLockedDraft;
        void Log(string text, string stack, LogType type)
        {
            if (expectLockedDraft && type == LogType.Exception && text.Contains("IOException") &&
                text.Contains(".sav.tmp")) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                Fault("Journal · " + text + " · " + (stack ?? "").Split('\n')[0]);
        }
        void Fault(string text) { if (report.defauts.Count < 60 && !report.defauts.Contains(text)) report.defauts.Add(text); }
        void Checked(string text) => report.verifie.Add(text);
        void Value(string name, float v) => report.mesures.Add(new Measure { nom = name, valeur = v });

        void Finish()
        {
            Value("transition du sol · durée max s", groundTime);
            Value("transition du sol · image la plus lente ms", groundFrame);
            report.termine = true;
            File.WriteAllText(Path.Combine(folder, "revue.json"), JsonUtility.ToJson(report, true));
            Application.Quit(report.defauts.Count == 0 ? 0 : 3);
        }

        IEnumerator Guard(IEnumerator run)
        {
            while (true)
            {
                object step;
                try { if (!run.MoveNext()) break; step = run.Current; }
                catch (Exception e) { Fault("Revue interrompue · " + e.Message + " · " + e.StackTrace.Split('\n')[0]); break; }
                yield return step;
            }
            Finish();
        }

        // Also used by the independent checks during the growth of the park.
        internal sealed class LandmarkCheck : WalkClearance { }

        readonly LandmarkCheck landmarkCheck = new LandmarkCheck();
        int growthFrames;
        ParkGround lastLand;
        int lastVersion = -1;

        void LateUpdate()
        {
            if (game == null || report.termine || game.World == null || game.Session == null) return;
            var land = game.World.Land;
            if (lastLand == land && lastVersion == land.Version) return;
            lastLand = land;
            lastVersion = land.Version;
            landmarkCheck.Inspect(game, Fault);
            if (game.World.Scenery == null) return;
            if (land.Growing) growthFrames++;
            int obstacle = game.World.Scenery.FirstOnPavement(land);
            if (obstacle >= 0) Fault("Végétal sur un passage rendu · " + obstacle);
        }

        float groundTime, groundFrame;      // the longest of all waits: a measure has a single value

        IEnumerator WaitForGround()
        {
            // Draw first consumes the new level, then advances the actual surface and the plant fade.
            yield return null;
            // The game advances by a tenth of a second per frame at most. Count that time, not the
            // wall clock: a busy computer stretches the change, and only an endless one is a defect.
            float from = Time.realtimeSinceStartup, played = 0, slowest = 0;
            int first = Time.frameCount, version = game.World.Land.Version;
            while (game.World.Land.Growing || game.World.Scenery?.Moving == true)
            {
                if (played >= 6 || Time.realtimeSinceStartup >= from + 45)
                {
                    Fault($"Le sol ou les plantes restent en transition · sol {(game.World.Land.Growing ? "oui" : "non")} · plantes {(game.World.Scenery?.Moving == true ? "oui" : "non")}" +
                          $" · {played:0.0} s de jeu en {Time.realtimeSinceStartup - from:0.0} s · {Time.frameCount - first} images · {game.World.Land.Version - version} tracés");
                    yield break;
                }
                yield return null;
                played += Mathf.Min(Time.unscaledDeltaTime, .1f);
                slowest = Mathf.Max(slowest, Time.unscaledDeltaTime);
            }
            groundTime = Mathf.Max(groundTime, Time.realtimeSinceStartup - from);
            groundFrame = Mathf.Max(groundFrame, slowest * 1000);
        }

        void CheckDirection(string moment)
        {
            if (!OpeningView.Matches(game.lens, out float ratio))
                Fault("Orientation du sol incorrecte · " + moment + " · le parc doit monter vers la droite");
            else Checked("Vue haut droite · " + moment + " · " + Mathf.RoundToInt(ratio * 100) + " px à droite pour 100 px de montée");
        }

        void CheckOpening()
        {
            CheckDirection("ouverture");
            landmarkCheck.Inspect(game, Fault);
            var scenery = game.World.Skyline;
            int crowd = game.Session.Visitors.Count;
            int moving = game.Session.State.cars.Count(c => c.phase != CarPhase.Parked);
            int riding = game.Session.Visitors.Count(v => v.phase == Phase.Ride && v.goal >= 0 && game.Session.Site.facilities[v.goal].role == "activity");
            Checked("Simulation à la capture · " + moving + " véhicule(s) en mouvement, " + riding + " en activité");
            if (scenery.Pieces < 3 || !scenery.LandmarkVisible || scenery.Motions == 0)
                Fault("Relief, façade ou mouvement manquant sur la première carte");
            if (crowd == 0 && !report.premiereMinute) Fault("Aucun visiteur après la mise en route");
            else Checked("Mise en route · " + crowd + " visiteurs, " + scenery.Pieces + " ensembles, " + scenery.Motions + " mécanisme(s)");

            var park = game.Session;
            bool ride = false, service = false;
            for (int i = 0; i < park.Site.facilities.Length; i++)
            {
                var f = park.Site.facilities[i];
                if (park.State.facilities[i].level == 0 || f.fare <= 0 || f.levels.Length < 2) continue;
                ride |= f.role == "activity";
                service |= f.role != "activity" && f.role != "entrance" && f.role != "toilet";
            }
            if (!ride || !service) Fault("Départ sans activité et service payants distincts du guichet");
            else Checked("Activité et service payants ouverts dès le départ");
            if (!game.World.Information.HasValue) Fault("Office absent");
            CheckSales(park);
        }

        void CheckDirectory()
        {
            foreach (var f in game.Session.Site.facilities)
                if (Hud.Controls.Count(c => c.name == "voir-" + f.id) != 1)
                    Fault("Entrée de répertoire absente ou répétée · " + f.id);
            var park = game.Session;
            var project = park.Site.facilities.Where((f, i) => f.role == "activity" && park.State.facilities[i].level == 0)
                .OrderBy(f => f.zone).FirstOrDefault();
            if (project == null) return;
            var first = Hud.Controls.SkipWhile(c => c.name != "voir-parking").Skip(1).FirstOrDefault();
            if (first?.name != "voir-" + project.id) Fault("Projet absent après le parking · " + project.id);
            else Checked("Prochaine attraction · " + project.label);
        }

        IEnumerator Arrival()
        {
            yield return new WaitForSecondsRealtime(1.7f);
            game.Speed = 0;
            var park = game.Session;
            long coins = park.Coins;
            yield return Shot("1-accueil");
            CheckOpening();
            if (!(game.World.Information is Bounds box)) yield break;
            Vector3 at = game.lens.WorldToViewportPoint(box.center);
            if (at.x < .05f || at.x > .95f || at.y < .12f || at.y > .91f) Fault("Office hors écran");
            yield return Click(game.lens.WorldToScreenPoint(box.center));
            yield return new WaitForSecondsRealtime(.65f);
            if (Hud.Current != ParkHud.Page.Places) { Fault("Office sans répertoire"); yield break; }
            CheckDirectory();
            yield return Shot("2-office");
            yield return new WaitForSecondsRealtime(.32f);
            var gate = Find("voir-" + Array.Find(park.Site.facilities, f => f.role == "entrance").id);
            if (gate == null) { Fault("Guichet inaccessible"); yield break; }
            yield return Click(Center(gate));
            yield return new WaitForSecondsRealtime(.72f);
            if (Hud.Current != ParkHud.Page.Facility) { Fault("Fiche absente"); yield break; }
            yield return Click(Center(Find("close")));
            yield return new WaitForSecondsRealtime(.7f);
            if (Hud.Current != ParkHud.Page.Places || coins != park.Coins) Fault("Retour au répertoire ou solde");
            else Checked("Office → annuaire complet → guichet → retour sans débit");
            Hud.CloseSheet();
            game.Recenter();
            yield return new WaitForSecondsRealtime(.8f);
            CheckDirection("recentrage");
            for (int i = 0; i < park.Site.facilities.Length; i++)
            {
                var f = park.Site.facilities[i];
                if (f.openLevel <= 0) continue;
                var point = game.lens.WorldToViewportPoint(new Vector3(f.x,1,f.z));
                if (point.x < .035f || point.x > .965f || point.y < .12f || point.y > .91f) Fault("Cible hors cadre · " + f.id);
                yield return Click(game.lens.WorldToScreenPoint(new Vector3(f.x,1,f.z)));
                yield return new WaitForSecondsRealtime(.36f);
                if (Hud.Current != ParkHud.Page.Facility || Hud.Selection != i) Fault("Fiche depuis la carte · " + f.id);
                else Checked("Fiche depuis la carte · " + f.id);
                Hud.CloseSheet();
                game.Recenter();
                yield return new WaitForSecondsRealtime(.6f);
            }
            if (coins != park.Coins) Fault("Débit inattendu");
            yield return ExpansionGuide();
        }

        IEnumerator ExpansionGuide()
        {
            var park = game.Session;
            long coins = park.Coins;
            var target = ParkHud.FirstExpansion(park);
            if (!target.HasValue) yield break;
            float deadline = Time.unscaledTime + 12f;
            while (Find("guide") == null && Time.unscaledTime < deadline) yield return null;
            var hint = Find("guide");
            if (hint == null) { Fault("Agrandissement disponible sans repère"); yield break; }
            yield return new WaitForSecondsRealtime(.32f);
            yield return Shot("3-agrandissement");
            yield return Click(Center(hint));
            yield return new WaitForSecondsRealtime(.75f);
            if (Hud.Current != ParkHud.Page.Facility || Hud.Selection != target.Value.Index || coins != park.Coins)
                Fault("Le repère doit ouvrir la bonne fiche sans débit");
            else Checked("Repère d’agrandissement · " + park.Site.facilities[target.Value.Index].label + " · fiche ouverte sans débit");
        }

        // Separate state, normal prices, no bonus and no changes to the player's wallet.
        void CheckSales(ParkSession park)
        {
            var sales = new long[park.Site.facilities.Length];
            var simulation = ParkPanorama.Open(park.Site);
            long start = simulation.Tick;
            var firstSale = new long[sales.Length];
            Value("amorce_pas", start);
            if (start != 0 || simulation.Visitors.Count != 0 || simulation.State.cars.Count != 0)
                Fault("Une partie neuve commence avec des visiteurs ou des voitures garées");
            else Checked("Premier pas · parc prêt, sans visiteur ni voiture garée");
            simulation.Changed += e =>
            {
                if (e.Kind != ParkEventKind.Sale || e.Coins <= 0) return;
                sales[e.Index] += e.Coins;
                if (firstSale[e.Index] == 0) firstSale[e.Index] = simulation.Tick - start;
            };
            for (int t = 0; t < 180*ParkSession.Hz; t++) simulation.Step();
            for (int i = 0; i < sales.Length; i++)
            {
                var f = park.Site.facilities[i];
                if (f.openLevel <= 0 || f.fare <= 0) continue;
                int served = simulation.State.facilities[i].served;
                Value("premiere_vente_pas_" + f.id, firstSale[i]);
                if (served < 1 || sales[i] < 1) Fault("Aucune vente en 180 s · " + f.id);
                else Checked(f.id + " · " + served + (served == 1 ? " passage" : " passages")
                    + " en 180 s · " + sales[i] + " pièces · première vente à " + (firstSale[i] / (float)ParkSession.Hz).ToString("0.0") + " s");
            }
        }

        void RecordLandscape(string phase)
        {
            string key = "paysage_" + phase + "_";
            var center = game.View.Center;
            Value(key + "x", center.x);
            Value(key + "z", center.z);
            Value(key + "largeur", game.View.Width);
            var scenery = game.World.Scenery;
            if (scenery != null && scenery.Moving)
                Fault("Paysage en transition à la mesure · " + phase);
            Value(key + "elements", scenery == null ? 0 : scenery.plan.plants.Count);
            Value(key + "visibles", scenery == null ? 0 : LandscapeReview.WritePlan(scenery,
                Path.Combine(folder, "paysage-" + phase + ".csv"), true));
        }

        IEnumerator Run()
        {
            report.premiereMinute = Array.IndexOf(Environment.GetCommandLineArgs(), "-park-first-minute-only") >= 0;
            if (report.premiereMinute)
            {
                game.Speed = 0;
                game.World.Crowd.Capture(game.Session);
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-park-arrival-only") >= 0)
            {
                yield return Arrival();
                yield break;
            }
            yield return Size(486, 864);
            yield return Opening();
            yield return new WaitForSecondsRealtime(report.premiereMinute ? .2f : 1.2f);
            report.masquee = !Application.isBatchMode && !Application.isFocused;
            yield return Settle();
            if (!report.premiereMinute)
            {
                Value("cas géométriques de passage", WalkClearance.CheckExamples(Fault));
                RecordLandscape("accueil");
            }
            yield return Shot("1-accueil");
            FirstView();
            CheckOpening();
            if (!report.premiereMinute)
            {
                // Bracket exposure at the same opening pose. The two alternatives
                // only belong to the review, never to the saved preferences.
                float power = game.sun.intensity, initialSpeed = game.Speed;
                game.Speed = 0;
                try
                {
                    Value("lumiere_initiale", power);
                    foreach (var (suffix, factor) in new[] { ("douce", .8f), ("forte", 1.2f) })
                    {
                        game.sun.intensity = power * factor;
                        Value("lumiere_" + suffix, game.sun.intensity);
                        yield return Shot("1-lumiere-" + suffix);
                    }
                }
                finally { game.sun.intensity = power; game.Speed = initialSpeed; }
                yield return Country("depart");
                yield return Audience("première activité", "1-tribune");
            }
            if (report.premiereMinute)
            {
                yield return DirectoryFromMap();
                yield return FirstMinute();
                yield break;
            }
            bool directoryOnly = Array.IndexOf(Environment.GetCommandLineArgs(), "-park-directory-only") >= 0;
            yield return DirectoryFromMap();
            if (directoryOnly) yield break;
            float openingSpeed = game.Speed;
            game.Speed = 0;
            try
            {
                foreach (var (w, h) in new[] { (390, 844), (360, 640) })
                {
                    yield return Size(w, h);
                    var original = game.ReviewOpening();
                    try
                    {
                        yield return Settle();
                        var v = game.View;
                        string prefix = $"portrait_{w}_{h}_";
                        Value(prefix + "x", v.Center.x);
                        Value(prefix + "z", v.Center.z);
                        Value(prefix + "largeur", v.Width);
                        FirstView(prefix);
                        yield return Shot($"1-accueil-{w}x{h}");
                    }
                    finally { game.ReviewOpening(original); }
                }
                yield return Size(486, 864);
            }
            finally { game.Speed = openingSpeed; }
            yield return new WaitForSecondsRealtime(.45f);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-park-exploration-only") >= 0)
            {
                yield return Explore();
                yield break;
            }
            if (game.Session.HasEvent) yield return Commerce();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-market-only") >= 0) yield break;
            yield return Gestures();
            yield return Growth();
            yield return Screens();
            yield return ReviewWorks();
            yield return Saves();
            yield return States();
            yield return Full();
            yield return Tour(game.Session);
            yield return LoadedRides();
            Value("allées contrôlées sous le relief", landmarkCheck.Checks);
            Value("couples pièce fixe hors relief et allée", landmarkCheck.PieceChecks);
            Value("couples rotation et allée", landmarkCheck.SpinnerChecks);
            if (landmarkCheck.Checks == 0) Fault("Aucune allée contrôlée sous le relief");
            if (game.World.Scenery != null)
            {
                Value("images de croissance contrôlées", growthFrames);
                if (growthFrames == 0) Fault("Aucune transition de terrain observée");
            }
            yield return Load();
            // The shorter arrival, directory, commerce, exploration and first-minute runs all exit earlier.
            report.integrale = true;
        }

        static ParkOffer? FirstAffordable(ParkSession park)
        {
            ParkOffer? first = null;
            void Keep(ParkOffer offer)
            {
                if (offer.Available && offer.Cost >= 0 && (!first.HasValue || offer.Cost < first.Value.Cost))
                    first = offer;
            }
            for (int i = 0; i < park.Site.facilities.Length; i++)
            {
                Keep(park.Quote(Upgrade.Level, i));
                if (!park.Raised(i)) continue;
                Keep(park.Quote(Upgrade.Speed, i));
                Keep(park.Quote(Upgrade.Fare, i));
            }
            Keep(park.Quote(Upgrade.Parking, 0));
            if (park.State.zones < park.Site.zones.Length) Keep(park.Quote(Upgrade.Zone, park.State.zones));
            return first;
        }

        IEnumerator FirstMinute()
        {
            var park = game.Session;
            if (park.Unlimited || game.Maximum) { Fault("La première minute exige une partie normale neuve."); yield break; }
            const long depart = 0;      // counted from the first instant of the game, empty park included
            var choice = ParkHud.FirstExpansion(park) ?? FirstAffordable(park);
            while (!choice.HasValue && park.Tick - depart < 60 * ParkSession.Hz)
            {
                park.Step();
                game.World.Crowd.Capture(park);
                choice = ParkHud.FirstExpansion(park) ?? FirstAffordable(park);
                if (park.Tick % 90 == 0) yield return null;
            }
            if (!choice.HasValue)
            {
                Fault("Aucun achat accessible après 60 secondes de simulation à partir de l’accueil.");
                yield break;
            }
            var offer = choice.Value;
            bool parking = offer.Kind == Upgrade.Parking, terrain = offer.Kind == Upgrade.Zone;
            string id = parking ? "parking" : terrain ? "terrain-" + offer.Index : park.Site.facilities[offer.Index].id;
            string lieu = parking ? "Parking" : terrain ? park.Site.zones[offer.Index].label : park.Site.facilities[offer.Index].label;
            var mesure = new PurchaseReview {
                lieu = lieu, prix = offer.Cost, secondes = (park.Tick - depart) / (float)ParkSession.Hz,
                action = offer.Kind switch {
                    Upgrade.Level => offer.Level == 0 ? "Ouvrir" : "Améliorer",
                    Upgrade.Speed => "Personnel", Upgrade.Fare => "Tarif",
                    Upgrade.Zone => "Acheter le terrain", _ => "Agrandir le parking"
                },
                niveauAvant = offer.Level, avant = park.Coins
            };
            report.achat = mesure;
            bool keepLandmark = offer.Kind == Upgrade.Level && offer.Level > 0 && game.World.Skyline.LandmarkVisible;
            // Check the dock as the office closes, even when the map offers a shortcut.
            bool guided = ParkHud.FirstExpansion(park).HasValue;
            yield return TapReview("facilities");
            if (Hud.Current != ParkHud.Page.Places) { Fault("Le bouton Parc n’ouvre pas la liste."); yield break; }
            yield return TapReview("voir-" + id);
            var page = parking ? ParkHud.Page.Parking : terrain ? ParkHud.Page.Zone : ParkHud.Page.Facility;
            if (Hud.Current != page || !parking && Hud.Selection != offer.Index)
            {
                Fault("Fiche de l’achat introuvable · " + lieu);
                yield break;
            }
            if (guided)
            {
                Hud.CloseSheet();
                game.Deselect();
                game.Recenter();
                yield return ExpansionGuide();
                if (Hud.Current != page || Hud.Selection != offer.Index)
                {
                    Fault("Le répertoire et le repère n’ouvrent pas la même fiche · " + lieu);
                    yield break;
                }
            }
            if (park.Coins != mesure.avant) { Fault("Débit avant la confirmation du premier achat."); yield break; }
            string bouton = terrain ? "acheter-terrain" : offer.Kind switch {
                Upgrade.Speed => "upgrade-1", Upgrade.Fare => "upgrade-2", _ => "upgrade-0"
            };
            var control = Find(bouton);
            if (control == null) { Fault("Commande d’achat introuvable · " + lieu); yield break; }
            Hud.Sheet?.Q<ScrollView>()?.ScrollTo(control);
            yield return Settle();
            yield return Shot("2-premier-achat");
            int achats = 0;
            void Compter(ParkEvent e)
            {
                if (e.Kind != ParkEventKind.Purchased) return;
                achats++;
                if (e.Upgrade != offer.Kind || e.Index != offer.Index || e.Coins != offer.Cost)
                    Fault("Le bouton a acheté une autre offre que celle attendue.");
            }
            park.Changed += Compter;
            try { yield return TapReview(bouton); }
            finally { park.Changed -= Compter; }
            mesure.apres = park.Coins;
            if (achats != 1 || mesure.apres != mesure.avant - offer.Cost)
            {
                Fault("Le premier achat doit débiter exactement une fois le prix affiché.");
                yield break;
            }
            // Occupied rides finish their current cycle before the new level can open.
            // Extend the normal deadline only while the old layout is still clearing.
            bool sawWait = false;
            int deadline = 90 * ParkSession.Hz;
            for (int i = 0; i < deadline && park.Quote(offer.Kind, offer.Index).Level == offer.Level; i++)
            {
                park.Step();
                game.World.Crowd.Capture(park);
                if (i % 90 == 89) yield return null;
                bool draining = offer.Kind == Upgrade.Level && park.State.facilities[offer.Index].draining;
                bool clearingLot = parking && park.State.parkingAt != 0 && park.Tick >= park.State.parkingAt;
                if (!sawWait && (draining || clearingLot))
                {
                    sawWait = true;
                    deadline = 240 * ParkSession.Hz;
                    yield return new WaitForSecondsRealtime(.32f);
                    Inspect(clearingLot ? "libération du parking" : "attente du dernier client");
                    float progress = clearingLot ? park.ParkingBuildProgress : park.BuildProgress(offer.Index);
                    if (progress >= 1 || park.Quote(offer.Kind, offer.Index).Available)
                        Fault("Un chantier non libéré est déjà annoncé comme terminé.");
                    yield return Shot("2-fin-travaux");
                }
            }
            mesure.niveauApres = park.Quote(offer.Kind, offer.Index).Level;
            if (mesure.niveauApres != offer.Level + 1)
            {
                Fault("L’effet du premier achat ne s’applique pas au niveau attendu.");
                yield break;
            }
            mesure.apresEffet = park.Coins;
            mesure.verifie = true;
            Checked("Premier achat accessible, payé par le HUD et appliqué en partie normale");
            yield return Settle();
            if (keepLandmark && !game.World.Skyline.LandmarkVisible)
                Fault("Le premier agrandissement a fait disparaître le décor de l’attraction.");
            yield return Shot("3-premier-effet");
            Hud.CloseSheet();
            game.Deselect();
            yield return new WaitForSecondsRealtime(.35f);
            yield return FirstRides(park);
        }

        // A closed sheet stays on screen while it slides away. Measure that time
        // instead of assuming it: a slow frame must not be read as a hidden button.
        float slide; int slideFrames;
        IEnumerator SheetGone(string where)
        {
            float from = Time.realtimeSinceStartup; int first = Time.frameCount;
            while (Hud.Sliding && Time.realtimeSinceStartup < from + 3) yield return null;
            if (Hud.Sliding) Fault(where + " · la fiche fermée reste à l’écran");
            float took = Time.realtimeSinceStartup - from;
            if (took > slide) { slide = took; slideFrames = Time.frameCount - first; }
            yield return null;      // the layout follows the removal
        }

        IEnumerator TapReview(string id)
        {
            // A closing sheet hides its parent controls until the slide has finished.
            // Wait for the real hit target, also when the simulation is paused.
            float limit = Time.realtimeSinceStartup + 3;
            HudControl control;
            while ((control = Find(id)) == null && Time.realtimeSinceStartup < limit) yield return null;
            if (control == null) { Fault("Commande introuvable · " + id); yield break; }
            while (id == "facilities" && !Hud.FreeMap && Time.realtimeSinceStartup < limit) yield return null;
            if (id == "facilities" && !Hud.FreeMap) { Fault("Le répertoire reste bloqué après la fermeture."); yield break; }
            Hud.Sheet?.Q<ScrollView>()?.ScrollTo(control);
            yield return null;
            yield return Click(Center(control));
            yield return new WaitForSecondsRealtime(.42f);
        }

        Rect OnScreen(Bounds vehicle)
        {
            Vector2 first = game.lens.WorldToScreenPoint(vehicle.center);
            Vector2 low = first, high = first;
            for (int i = 0; i < 8; i++)
            {
                var sign = new Vector3((i & 1) == 0 ? 1 : -1, (i & 2) == 0 ? 1 : -1, (i & 4) == 0 ? 1 : -1);
                Vector2 pixel = game.lens.WorldToScreenPoint(vehicle.center + Vector3.Scale(sign, vehicle.extents));
                low = Vector2.Min(low, pixel);
                high = Vector2.Max(high, pixel);
            }
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        // Orthographic projection of a world box is the sum of three projected
        // half-edges. The normals to those edges are all the separating axes.
        // A positive margin is a lower bound on the gap between the two meshes.
        static float BoxMargin(Vector2 delta, Vector2 x, Vector2 y, Vector2 z)
        {
            float gap = float.NegativeInfinity;
            void Test(Vector2 edge)
            {
                if (edge.sqrMagnitude < 1e-12f) return;
                var axis = Vector2.Perpendicular(edge).normalized;
                float radius = Mathf.Abs(Vector2.Dot(x, axis)) + Mathf.Abs(Vector2.Dot(y, axis))
                    + Mathf.Abs(Vector2.Dot(z, axis));
                gap = Mathf.Max(gap, Mathf.Abs(Vector2.Dot(delta, axis)) - radius);
            }
            Test(x); Test(y); Test(z);
            return gap;
        }

        void CheckProjection()
        {
            // The two diamond tips overlap on each screen axis, but miss along
            // the diagonal. Keep an actual intersection and a contact as controls.
            Vector2 a = new Vector2(1, 1), b = new Vector2(1, -1);
            float Gap(float s, float height = 0) => BoxMargin(s * a, a, b, height * Vector2.up);
            if (!game.lens.orthographic || Mathf.Abs(Gap(1.5f) - Mathf.Sqrt(.5f)) > .001f ||
                Mathf.Abs(Gap(1)) > .001f || Gap(.99f) >= 0 || Gap(1.5f, 1.1f) >= 0 || Gap(-1.5f) <= 0)
                Fault("Projection des véhicules · séparation, contact ou chevauchement mal classé");
            else Checked("Véhicules · cinq témoins de séparation à l’écran");
        }

        float ScreenMargin(Vector2 delta, Vector3 extent)
        {
            Vector2 origin = game.lens.WorldToScreenPoint(Vector3.zero);
            Vector2 x = (Vector2)game.lens.WorldToScreenPoint(Vector3.right) - origin;
            Vector2 y = (Vector2)game.lens.WorldToScreenPoint(Vector3.up) - origin;
            Vector2 z = (Vector2)game.lens.WorldToScreenPoint(Vector3.forward) - origin;
            return BoxMargin(delta, x * extent.x, y * extent.y, z * extent.z);
        }

        int vehicleFrames, vehicleOverlap, vehicleStops;
        float minStopGap = float.PositiveInfinity;
        void CheckVehicles(string phase, bool atStop = false)
        {
            if (!(game.World.EventBounds is Bounds van) || !(game.World.CoachBounds is Bounds coach))
            {
                if (atStop) Fault("Deux véhicules attendus à l’arrêt · " + phase);
                return;
            }
            if (van.Intersects(coach)) Fault("Le véhicule de visite traverse le car · " + phase);
            var a = OnScreen(van);
            var b = OnScreen(coach);
            var frame = new Rect(0, 0, Screen.width, Screen.height);
            if (!frame.Overlaps(a) || !frame.Overlaps(b))
            {
                if (atStop) Fault("Véhicule hors du cadre · " + phase);
                return;
            }
            float Margin(Vector3 extent) => ScreenMargin(a.center - b.center, extent);
            float gap = Margin(van.extents + coach.extents);
            if (!atStop)
            {
                vehicleFrames++;
                if (gap < 0) vehicleOverlap++;
            }
            if (Margin(van.extents) <= 0 || Margin(coach.extents) <= 0)
                Fault("Un véhicule masque le centre de l’autre · " + phase);
            if (!atStop) return;
            vehicleStops++;
            minStopGap = Mathf.Min(minStopGap, Mathf.Max(0, gap));
            if (gap <= 0 || !frame.Contains(a.min) || !frame.Contains(a.max) ||
                !frame.Contains(b.min) || !frame.Contains(b.max))
                Fault("Silhouettes de véhicules coupées ou superposées à l’arrêt · " + phase);
            if (!game.World.OnEvent(game.lens.ScreenPointToRay(a.center)) || Hud.BlocksWorld(a.center)
                || game.World.OnEvent(game.lens.ScreenPointToRay(b.center)))
                Fault("Cible de visite masquée ou confondue avec le car · " + phase);
        }

        IEnumerator VehicleViews(Vector3 at)
        {
            foreach (var (w, h) in new[] { (486, 864), (390, 844), (360, 640) })
            {
                yield return Size(w, h);
                foreach (float width in new[] { 22f, 66f })
                {
                    game.View.Aim(at, width, true);
                    yield return Settle();
                    CheckVehicles($"{w}×{h} · largeur {width}", true);
                    if (w == 360)
                        yield return Shot(width < 30 ? "1-visite-proche" : "1-visite-large");
                }
            }
            yield return Size(486, 864);
            game.View.Reset(true);
            yield return Settle();
        }

        IEnumerator ScheduledBus(Bounds van)
        {
            var site = game.Session.Site;
            int level = Array.FindIndex(site.parking.levels, x => x.shuttleSeats > 0);
            if (level < 0) yield break;
            var state = WorksState(site);
            state.parkingLevel = level + 1;
            var timetable = new ParkSession(site, state);
            float period = site.parking.levels[level].shuttleSeconds;
            int ticks = Mathf.CeilToInt(period * ParkSession.Hz), seen = 0, overlap = 0;
            var frame = new Rect(0, 0, Screen.width, Screen.height);
            Rect delivery = OnScreen(van);
            float stopGap = 0;
            try
            {
                for (int k = 0; k < ticks; k++)
                {
                    float time = state.shuttleAt * ParkSession.StepSeconds + k * ParkSession.StepSeconds;
                    if (!(game.World.ReviewBus(timetable, time) is Bounds bus)) continue;
                    if (bus.Intersects(van)) Fault("Navette régulière · collision avec la visite à quai");
                    Rect box = OnScreen(bus);
                    if (!frame.Overlaps(box)) continue;
                    seen++;
                    var delta = delivery.center - box.center;
                    float gap = ScreenMargin(delta, van.extents + bus.extents);
                    if (gap < 0) overlap++;
                    if (ScreenMargin(delta, bus.extents) <= 0 ||
                        game.World.OnEvent(game.lens.ScreenPointToRay(box.center)))
                        Fault("Navette régulière · confusion ou masquage de la visite");
                    if (k == 0)
                    {
                        if (!frame.Contains(box.min) || !frame.Contains(box.max))
                            Fault("Navette régulière coupée à l’arrêt");
                        stopGap = gap;
                        yield return Settle();
                        yield return Shot("1-visite-navette");
                    }
                }
                if (!(stopGap > 0) || seen < 2) Fault("Navette régulière et visite non vérifiées");
                Value("visite_navette_niveau", level + 1);
                Value("visite_navette_pas", ticks);
                Value("visite_navette_positions", seen);
                Value("visite_navette_recouvrements", overlap);
                Value("visite_navette_ecart_px", stopGap);
            }
            finally { game.World.ReviewBus(null, 0); }
            string met = game.World.ReviewLane(timetable, state.shuttleAt * ParkSession.StepSeconds, period, out int meetings);
            if (met != null) Fault("Navette régulière · contact avec " + met);
            else if (meetings == 0) Fault("Navette régulière · croisements non vérifiés");
            else Checked("Navette régulière sans contact avec le mobilier du parvis, la visite ni le car en mouvement");
            yield return null;
        }

        IEnumerator Commerce()
        {
            CheckProjection();
            IEnumerator Tap(string id)
            {
                yield return null;
                yield return null;
                var b = Hud.Screen_.Q<Button>(id);
                if (b == null || !Shown(b) || !b.enabledInHierarchy) { Fault("Commande inaccessible · " + id); yield break; }
                if (b.worldBound.height < 43.9f) Fault("Cible trop petite · " + id);
                yield return Click(Center(b));
                yield return null;
            }
            var market=Hud.Market;
            yield return Tap("boutique");
            if (market.ScreenId != "boutique") { Fault("Le joyau ne donne pas accès à la boutique."); yield break; }
            yield return Shot("1-boutique");
            yield return Tap("onglet-joyaux");
            yield return Shot("1-joyaux");
            yield return Tap("fermer-commerce");
            if (market.IsOpen || Hud.IsOpen) Fault("Boutique non refermée ou clic transmis à la carte.");
            else Checked("Ouverture de la boutique au pointeur et retour à la carte");
            var state=game.Session.State;
            var saved=state.wallet.Copy();
            var wallet=state.wallet;
            wallet.flightAt=wallet.clock+1;
            wallet.MapSecond(game.Session.StandardMinute,true,true);
            // The visit may wait for the regular shuttle before it sets off.
            const float shuttlePass = 15;
            float limit=Time.realtimeSinceStartup+13+shuttlePass;
            while (!game.World.Stopped && Time.realtimeSinceStartup < limit) yield return null;
            yield return Shot("1-evenement");
            if (!(game.World.EventBounds is Bounds bounds)) { Fault("Véhicule de visite absent."); yield break; }
            Vector3 center = bounds.center;
            var spot = game.lens.WorldToViewportPoint(center);
            if (spot.x < .05f || spot.x > .95f || spot.y < .13f || spot.y > .9f)
                Fault("Arrêt de la visite hors du cadre de départ.");
            game.View.Aim(center,12,true);
            yield return new WaitForSecondsRealtime(.35f);
            yield return Shot("1-vehicule");
            yield return Tap("escale");
            if (market.ScreenId != "escale") Fault("Impossible de toucher l’événement.");
            yield return Tap("voir-escale");
            yield return Tap("annuler-video");
            if (market.ScreenId != "escale" || state.wallet.offer==Tycoon.Commerce.VisitOffer.None)
                Fault("Annuler une vidéo consomme la prime.");
            else Checked("Vidéo interrompue sans consommation de l’offre");
            yield return Tap("passer-escale");
            game.Recenter();
            // The coach can still be parked when the following delivery reaches the gate.
            // Simulate this short overlap with the actual coach, keeping its passengers on board.
            limit = Time.realtimeSinceStartup + 14 + shuttlePass;
            bool scraped = false;
            while (game.World.EventBounds.HasValue && Time.realtimeSinceStartup < limit) { scraped |= game.World.EventOnPad; yield return null; }
            if (game.World.EventBounds.HasValue) Fault("Le véhicule ne repart pas après le refus.");
            if (scraped) Fault("Le véhicule de visite traverse le banc ou le bac du parvis en repartant.");
            else Checked("Demi-tour du véhicule de visite sans toucher le mobilier du parvis");
            float speed = game.Speed;
            game.Speed = 0;
            wallet = state.wallet;
            var queue = wallet.queue;
            var oldArrival = state.coachArrival;
            try
            {
                wallet.queue = Tycoon.Commerce.GuestWallet.CoachSize;
                state.coachArrival = game.Session.Tick;
                yield return null;
                if (!market.BayFree) Fault("La voie du car bloque la visite après le stationnement.");
                wallet.flightAt = wallet.clock + 1;
                wallet.MapSecond(game.Session.StandardMinute, game.Session.CoachAvailable, market.BayFree);
                limit = Time.realtimeSinceStartup + 14;
                while (!game.World.Stopped && Time.realtimeSinceStartup < limit)
                {
                    CheckVehicles("arrivée");
                    yield return null;
                }
                yield return Shot("1-visite-et-car");
                if (!(game.World.EventBounds is Bounds second) || !(game.World.CoachBounds is Bounds coach))
                    Fault("Les deux véhicules ne sont pas présents ensemble.");
                else
                {
                    if (second.Intersects(coach) || (second.center - center).sqrMagnitude > .01f)
                        Fault("L’arrêt de la visite dépend du car ou chevauche son quai.");
                    CheckVehicles("ouverture", true);
                    int entering = vehicleFrames;
                    yield return ScheduledBus(second);
                    yield return VehicleViews((second.center + coach.center) * .5f);
                    Vector3 pixel = game.lens.WorldToScreenPoint(second.center);
                    if (Hud.BlocksWorld(pixel)) Fault("Une commande recouvre le véhicule.");
                    yield return Click(pixel);
                    if (market.ScreenId != "escale") Fault("Le toucher du véhicule n’ouvre pas la visite.");
                    else
                    {
                        Checked("Offre identique par le bouton et par le véhicule avec un car à quai");
                        yield return Tap("passer-escale");
                        limit = Time.realtimeSinceStartup + 14;
                        while (game.World.EventBounds.HasValue && Time.realtimeSinceStartup < limit)
                        {
                            CheckVehicles("départ");
                            yield return null;
                        }
                        if (entering == 0 || vehicleFrames <= entering || vehicleStops != 7 || game.World.EventBounds.HasValue)
                            Fault("Visite et car · trajet incomplet ou cadrage non vérifié");
                        Value("visite_arrivee_images", entering);
                        Value("visite_depart_images", vehicleFrames - entering);
                        Value("visite_recouvrements", vehicleOverlap);
                        Value("visite_cadrages", vehicleStops);
                        Value("visite_ecart_px", vehicleStops == 0 ? 0 : minStopGap);
                    }
                }
            }
            finally
            {
                state.coachArrival = oldArrival;
                wallet.queue = queue;
                game.Speed = speed;
            }
            wallet=state.wallet;
            wallet.RememberReturn(120,3600);
            yield return null;
            yield return null;
            if (market.ScreenId!="absence") Fault("Gains hors ligne invisibles.");
            yield return Shot("1-retour");
            yield return Tap("absence-simple");
            if (state.wallet.baseCash!=0 || market.IsOpen) Fault("Refus de la vidéo impossible.");
            else Checked("Gains normaux conservés sans pub");
            state.wallet=saved;
            game.Save(false);
            yield return new WaitForSecondsRealtime(.7f);
        }

        // ------------------------------------------------------------ pointer
        IEnumerator Point(Vector2 at, bool down, float wheel = 0)
        {
            var s = new MouseState { position = at, scroll = new Vector2(0, wheel) };
            if (down) s = s.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left);
            InputSystem.QueueStateEvent(mouse, s);
            yield return null;
        }

        IEnumerator Click(Vector2 at) { yield return Point(at, false); yield return Point(at, true); yield return Point(at, false); yield return null; }

        IEnumerator Drag(Vector2 a, Vector2 b)
        {
            yield return Point(a, false);
            yield return Point(a, true);
            for (int i = 1; i <= 8; i++) yield return Point(Vector2.Lerp(a, b, i / 8f), true);
            yield return Point(b, false);
            yield return null;
        }

        // A half-hidden attraction on the very first screen reads as a mistake.
        void FirstView(string prefix = "")
        {
            var spec = game.Session.Site;
            for (int i = 0; i < spec.facilities.Length; i++)
            {
                var f = spec.facilities[i];
                if (f.openLevel <= 0) continue;
                float left = game.lens.WorldToViewportPoint(new Vector3(f.x - f.width * .5f, 0, f.z)).x, right = game.lens.WorldToViewportPoint(new Vector3(f.x + f.width * .5f, 0, f.z)).x;
                float low = game.lens.WorldToViewportPoint(new Vector3(f.x, 0, f.z)).y;
                if (left < 0 || right > 1 || low < .12f || low > .92f) Fault("Coupé sur le premier écran : " + f.label);
                float peak = game.lens.WorldToViewportPoint(game.OpeningPeak(f)).y;
                Value(prefix + "haut_" + f.id, peak);
                if (peak > .91f) Fault("Sommet derrière les compteurs : " + f.label);
            }
            var p = spec.parking;
            foreach (float x in new[] { p.levels[0].west + 1.5f, p.levels[0].east - 1.5f })
            {
                var at = game.lens.WorldToViewportPoint(new Vector3(p.x + x, 0, p.z - 2 + (p.levels[0].South + 7) * .5f));
                if (at.x < 0 || at.x > 1 || at.y < .11f) Fault("Parking coupé sur le premier écran");
            }
            if (report.defauts.Count == 0) Checked("Tout ce qui est ouvert au départ, parking compris, tient sur le premier écran");
        }

        IEnumerator DirectoryFromMap()
        {
            if (!(game.World.Information is Bounds box))
            {
                Fault("Le point d’information manque au premier écran.");
                yield break;
            }
            Vector3 at = game.lens.WorldToViewportPoint(box.center);
            if (at.x < .06f || at.x > .94f || at.y < .12f || at.y > .92f)
                Fault("Point d’information coupé sur le premier écran.");

            var park = game.Session;
            float speed = game.Speed;
            game.Speed = 0;
            long coins = park.Coins;
            try
            {
                yield return Click(game.lens.WorldToScreenPoint(box.center));
                yield return new WaitForSecondsRealtime(.55f);
                if (Hud.Current != ParkHud.Page.Places || !game.Framed())
                {
                    Fault("Le point d’information ne cadre pas le répertoire Parc.");
                    yield break;
                }
                CheckDirectory();
                yield return Shot("2-point-information");
                int entrance = Array.FindIndex(park.Site.facilities, f => f.role == "entrance");
                if (entrance < 0) { Fault("L’entrée manque dans le catalogue."); yield break; }
                var entry = Find("voir-" + park.Site.facilities[entrance].id);
                if (entry == null) { Fault("L’entrée manque dans le répertoire."); yield break; }
                yield return Click(Center(entry));
                yield return new WaitForSecondsRealtime(.35f);
                if (Hud.Current != ParkHud.Page.Facility || Hud.Selection != entrance)
                {
                    Fault("Le répertoire n’ouvre pas la fiche de l’entrée.");
                    yield break;
                }
                var close = Find("close");
                if (close == null) { Fault("La fiche ne propose pas de retour."); yield break; }
                yield return Click(Center(close));
                yield return new WaitForSecondsRealtime(.35f);
                if (Hud.Current != ParkHud.Page.Places || Find("voir-" + park.Site.facilities[entrance].id) == null)
                    Fault("Le retour ne retrouve pas le répertoire.");
                else if (game.Session != park || park.Coins != coins)
                    Fault("La navigation a changé la partie ou le solde.");
                else Checked("Point d’information visible et cliquable, fiche de l’entrée, retour au répertoire et solde intact");
            }
            finally
            {
                game.Speed = speed;
                Hud.CloseSheet();
                game.Deselect();
                game.Recenter();
            }
        }

        Vector2 Center(VisualElement v)
        {
            var root = Hud.Screen_.panel.visualTree.worldBound;
            var c = v.worldBound.center;
            return new Vector2(c.x / root.width * Screen.width, Screen.height - c.y / root.height * Screen.height);
        }

        HudControl Find(string id) => Hud.Controls.LastOrDefault(c => c.name == id && Shown(c));
        static bool Shown(VisualElement v)
        {
            if (v.panel == null || !(v.worldBound.width > 0)) return false;
            for (var p = v; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        IEnumerator Explore()
        {
            var mid = new Vector2(Screen.width * .5f, Screen.height * .45f);
            yield return Wheel(mid);
            float previous = game.Speed;
            game.Speed = 0;
            yield return FirstRides(game.Session);
            game.ToggleMaximum();
            yield return new WaitForSecondsRealtime(.6f);
            yield return Tour(game.Session);
            game.ToggleMaximum();
            game.Speed = previous;
        }

        IEnumerator FirstRides(ParkSession opening)
        {
            for (int i = 0; i < opening.Site.facilities.Length; i++)
                if (opening.Site.facilities[i].batch && opening.Site.facilities[i].openLevel > 0)
                    yield return RideView(opening, i, "2-debut-" + opening.Site.facilities[i].id);
        }

        // Read two submitted frames for the full team. The simulation remains
        // paused, so only the visual gestures are allowed to move.
        IEnumerator ReviewTeams(ParkSession sim)
        {
            bool previous = sim.State.reducedMotion;
            var crowd = game.World.Crowd;
            try
            {
                foreach (bool reduced in new[] { false, true })
                {
                    sim.State.reducedMotion = reduced;
                    yield return null;
                    yield return null;
                    var first = new Dictionary<(int, int), (string gesture, float frame)>();
                    for (int i = 0; i < sim.Site.facilities.Length; i++)
                    {
                        var f = sim.Site.facilities[i];
                        var team = game.World.ReviewTeam(f.id, sim.State.facilities[i].level);
                        for (int j = 0; j < team.Length; j++)
                            if (crowd.ReviewStaff(i, j, out var gesture, out var frame, out _))
                                first[(i, j)] = (gesture, frame);
                    }
                    yield return new WaitForSecondsRealtime(.16f);
                    for (int i = 0; i < sim.Site.facilities.Length; i++)
                    {
                        var f = sim.Site.facilities[i];
                        var team = game.World.ReviewTeam(f.id, sim.State.facilities[i].level);
                        string key = "équipe " + f.id;
                        if (crowd.ReviewStaff(i, team.Length, out _, out _, out _))
                            Fault(key + " · employé supplémentaire");
                        if (team.Length == 0) continue;
                        var gestures = new HashSet<string>();
                        int verified = 0, working = 0;
                        for (int j = 0; j < team.Length; j++)
                        {
                            var e = team[j];
                            var at = new Vector3(f.x + e.at[0], e.at[1], f.z + e.at[2]);
                            bool work = e.pose == "travail";
                            if (!first.TryGetValue((i, j), out var start) ||
                                !crowd.ReviewStaff(i, j, out var action, out float frame, out var position) ||
                                (at - position).sqrMagnitude > .000001f || action != start.gesture ||
                                (work ? action == "travail" : action != e.pose) ||
                                ((reduced || work) && (Mathf.Abs(frame - start.frame) < .001f) != reduced))
                            {
                                Fault($"{key} · poste {j + 1} · ancrage ou geste incorrect (réduit {reduced})");
                                continue;
                            }
                            if (work) { gestures.Add(action); working++; }
                            verified++;
                        }
                        Value(key + (reduced ? " · mode réduit" : " · en place"), verified);
                        if (!reduced)
                        {
                            Value(key + " · travail animé", working);
                            Value(key + " · gestes distincts", gestures.Count);
                            if (gestures.Count < Math.Min(5, working)) Fault(key + " · gestes répétitifs");
                        }
                    }
                }
            }
            finally { sim.State.reducedMotion = previous; }
            yield return null;
        }

        IEnumerator Tour(ParkSession sim)
        {
            float previous = game.Speed;
            game.Speed = 0;
            game.World.Crowd.Capture(sim);
            yield return ReviewTeams(sim);
            var p = sim.Site.parking;
            var lot = p.levels[sim.State.parkingLevel - 1];
            game.View.Aim(new Vector3(p.x, 0, p.z + 6), lot.east - lot.west + 14, true);
            yield return null;
            yield return Shot("3-quai");
            var zones = sim.Site.zones;
            game.View.Aim(new Vector3(0, 0, (zones[0].z0 + zones[zones.Length - 1].z1) / 2), 128, true);
            yield return Settle();
            CheckDirection("panorama");
            RecordLandscape("parc");
            yield return Shot("4-panorama");
            yield return ReviewDistricts();
            // Reach the same lateral limits as a drag on the player camera.
            var bounds = game.View.Limits;
            foreach (var (side, x) in new[] { ("ouest", bounds.min.x), ("est", bounds.max.x) })
            {
                game.View.Aim(new Vector3(x, 0, bounds.center.z), 66, true);
                yield return null;
                if (Mathf.Abs(game.View.Center.x - x) > .1f) Fault("Exploration impossible à l’" + side);
                yield return Shot("4-" + side);
            }
            bool first = true;
            for (int i = 0; i < sim.Site.facilities.Length; i++)
            {
                var f = sim.Site.facilities[i];
                if (f.batch)
                {
                    yield return RideView(sim, i, first ? "6-cycle" : "6-cycle-" + f.id);
                    first = false;
                    continue;
                }
                game.View.Aim(new Vector3(f.x, 0, f.z + .3f * f.height), Mathf.Max(f.width * 1.55f, 15), true);
                // A fast-forward skips the spacing between guests, which play applies at every step:
                // ten ordinary seconds first, so the photo shows what the player sees.
                for (int tick = 0; tick < 10 * ParkSession.Hz; tick++) { sim.Step(); game.World.Crowd.Capture(sim); }
                if (i == sim.Gate)
                {
                    // Show an actual transaction on the gate dial, with its visitor in place.
                    for (int tick = 0; tick < 120 * ParkSession.Hz && !sim.Visitors.Any(v => v.goal == i && v.phase == Phase.Ride &&
                        (sim.Tick - v.since) * 2 >= v.until - v.since); tick++)
                    {
                        sim.Step();
                        game.World.Crowd.Capture(sim);
                        if (tick % 120 == 0) yield return null;
                    }
                    yield return null;
                }
                else
                {
                    // A service is judged while it works: wait for real customers at their places.
                    // In a cabin, the photo waits for the second when every curtain is down: 6-cabines-* checks their movement.
                    int wanted = Math.Min(2, f.levels[sim.State.facilities[i].level - 1].slots);
                    bool cabin = f.levels[sim.State.facilities[i].level - 1].places?.Any(p => p.mode == "cabine") == true;
                    bool Settled(Visitor v) => !cabin || sim.Tick - v.since > ParkSession.Hz && v.until - sim.Tick > ParkSession.Hz;
                    bool Serving()
                    {
                        var served = sim.Visitors.Where(v => v.goal == i && (v.phase == Phase.Ride || cabin && (v.phase == Phase.Access || v.phase == Phase.Leave))).ToList();
                        return served.Count(v => v.phase == Phase.Ride) >= wanted && served.All(v => v.phase == Phase.Ride && Settled(v) || !cabin);
                    }
                    for (int tick = 0; tick < 600 * ParkSession.Hz && !Serving(); tick++)
                    {
                        // A quiet service rarely has two at once: after two minutes, one real customer is enough.
                        if (tick == 120 * ParkSession.Hz) wanted = 1;
                        sim.Step();
                        game.World.Crowd.Capture(sim);
                        if (tick % 120 == 0) yield return null;
                    }
                    yield return null;
                }
                // The simulation just jumped ahead: let the last step fade into the standing pose, as it does in play.
                yield return new WaitForSecondsRealtime(.3f);
                yield return Shot(i == sim.Gate ? "5-guichet" : "5-service-" + f.id);
            }
            game.Speed = previous;
        }

        // Use the same margins with natural and forced occupancy. A wider ride
        // needs room for the card on the left when the map offer is active.
        void FrameRide(FacilitySpec f)
        {
            game.View.Aim(new Vector3(f.x, 0, f.z + f.height * .42f), Mathf.Max(14, f.width * 1.65f, f.height), true);
        }

        IEnumerator RideView(ParkSession sim, int i, string name)
        {
            var f = sim.Site.facilities[i];
            FrameRide(f);
            // Advance both the crowd and the simulation, including the frame before the crest.
            bool AtCrest(long since, long until) =>
                Math.Abs(2 * (sim.Tick - since) - (until - since)) <= 2;
            int Aboard() => sim.Visitors.Count(v => v.goal == i && v.phase == Phase.Ride && AtCrest(v.since, v.until));
            for (int tick = 0; tick < 240 * ParkSession.Hz && Aboard() == 0; tick++)
            {
                sim.Step();
                game.World.Crowd.Capture(sim);
                if (tick % 180 == 0) yield return null;
            }
            yield return null;
            int riders = Aboard();
            Value(name + " · passagers", riders);
            if (riders == 0) Fault("Cycle sans passager à mi-parcours · " + f.label);
            else Checked("Passagers en mouvement · " + f.label);
            yield return Shot(name);
        }

        // Keep real population captures above. For each end level, separately saturate the
        // entrance on an isolated profile, then let the ordinary admission and ride code run.
        IEnumerator LoadedRides()
        {
            bool shortQueueChecked = false;
            var park = game.Session;
            float previous = game.Speed;
            game.Speed = 0;
            for (int i = 0; i < park.Site.facilities.Length; i++)
            {
                var f = park.Site.facilities[i];
                if (!park.IsCyclicRide(i))
                {
                    if (!f.batch)
                        foreach (int n in new[] { 1, f.levels.Length }.Distinct())
                        {
                            var places = f.levels[n - 1].places;
                            if (places == null) continue;
                            var slots = Enumerable.Range(0, places.Length).Where(k => places[k].mode == "cabine").ToArray();
                            if (slots.Length > 0) yield return CabinTrial(park, i, n, slots);
                        }
                    continue;
                }
                foreach (int n in new[] { 1, f.levels.Length }.Distinct())
                {
                    var stage = f.levels[n - 1];
                    string mode = stage.places?.FirstOrDefault()?.mode;
                    if (mode != "elevation" && mode != "manege") continue;
                    var preview = park.Preview(i, n, 1, 1);
                    yield return QueueTrial(park, i, n, mode, $"6-plein-{f.id}-{n}", preview.Queue, false);
                    // A saturated queue can be shorter than the physical platform.
                    // Exercise one small case on a copy, independent of the actual level settings.
                    if (!shortQueueChecked && n == 1 && preview.Slots >= 4 && preview.Queue > 3)
                    {
                        yield return QueueTrial(park, i, n, mode, $"6-file-courte-{f.id}-{n}", 3, true);
                        shortQueueChecked = true;
                    }
                }
            }
            game.Speed = previous;
            yield return null;
        }

        // Put two neighbouring cabins at different instants of service. The real
        // session advances the exits. No clocks or contacts in the live park change.
        IEnumerator CabinTrial(ParkSession original, int i, int n, int[] slots)
        {
            var f = original.Site.facilities[i];
            var level = f.levels[n - 1];
            string key = $"6-cabines-{f.id}-{n}";
            var state = WorksState(original.Site);
            state.facilities[i].level = n;
            int duration = Mathf.Max(ParkSession.Hz, Mathf.RoundToInt(level.seconds * ParkSession.Hz));
            state.tick = Math.Max(state.tick, duration);
            foreach (int slot in slots)
            {
                long start = state.tick - (slot == slots[0] ? 0 : duration / 2);
                state.visitors.Add(new Visitor {
                    id = ++state.nextVisitor, phase = Phase.Ride, paid = true, wants = 1, look = slot,
                    from = f.door, to = f.door, epoch = state.zones, goal = i, slot = slot, level = n,
                    since = start, until = start + duration
                });
            }
            var trial = new ParkSession(original.Site, state);
            long startTick = trial.Tick;
            game.ReviewQueue(trial);
            try
            {
                game.View.Aim(new Vector3(f.x, 0, f.z + .3f * f.height), Mathf.Max(f.width * 1.55f, 15), true);
                yield return WaitForGround();
                yield return new WaitForSecondsRealtime(.55f);
                var tops = new Dictionary<int, float>();
                void Advance(int ticks)
                {
                    while (trial.Tick < startTick + ticks)
                    {
                        trial.Step();
                        game.World.Crowd.Capture(trial);
                    }
                }
                // Compare mesh extents with the local floor, not the command sent to the renderer.
                bool Check(int slot, bool closed)
                {
                    var part = game.World.ReviewCurtain(i, slot);
                    if (!part || !part.gameObject.activeInHierarchy || !part.GetComponent<MeshRenderer>().enabled)
                    { Fault($"{key} · store {slot} absent"); return false; }
                    var bounds = part.GetComponent<MeshFilter>().sharedMesh.bounds;
                    float top = part.localPosition.y + bounds.max.y * part.localScale.y;
                    float y = part.localPosition.y + bounds.min.y * part.localScale.y - level.places[slot].ride[1];
                    if (!tops.ContainsKey(slot)) tops.Add(slot, top);
                    bool height = closed ? Mathf.Abs(y - .06f) < .02f : y >= 1.6f;
                    if (!height || Mathf.Abs(top - tops[slot]) > .01f)
                    { Fault($"{key} · store {slot} à {y:0.000} m, fermeture attendue {closed}"); return false; }
                    return true;
                }
                foreach (int slot in slots) Check(slot, slot != slots[0]);
                Advance(1 + duration / 4);
                yield return null;
                yield return null;
                int occupied = 0;
                foreach (int slot in slots)
                {
                    var guest = trial.Visitors.FirstOrDefault(v => v.goal == i && v.phase == Phase.Ride && v.slot == slot);
                    if (guest == null || !game.World.Crowd.ReviewPosition(guest.id, out _))
                        Fault($"{key} · personne absente à la place {slot}");
                    else if (Check(slot, true)) occupied++;
                }
                Value(key + " · stores fermés", occupied);
                yield return Shot(key);
                // Reduced motion must keep the occupied places covered.
                state.reducedMotion = true;
                yield return null;
                yield return null;
                foreach (int slot in slots) Check(slot, true);
                state.reducedMotion = false;
                Advance(duration);
                yield return null;
                yield return null;
                int open = 0;
                foreach (int slot in slots)
                    if (Check(slot, false)) open++;
                Value(key + " · stores ouverts", open);
            }
            finally { game.ReviewQueue(null); }
        }

        IEnumerator QueueTrial(ParkSession park, int i, int n, string mode, string key, int line, bool shorten)
        {
            var site = park.Site;
            if (shorten)
            {
                site = JsonUtility.FromJson<ParkSpec>(JsonUtility.ToJson(site));
                site.facilities[i].levels[n - 1].queue = line;
            }
            var f = site.facilities[i];
            var state = JsonUtility.FromJson<ParkState>(JsonUtility.ToJson(park.State));
            state.nextCarAt = long.MaxValue;
            state.cars.Clear();
            state.visitors.Clear();
            state.goal = park.Site.goals?.Length ?? 0;
            state.facilities[i] = new FacilityState { id = f.id, level = n };
            for (int k = 0; k < line; k++)
                state.visitors.Add(new Visitor {
                    id = ++state.nextVisitor, phase = Phase.Queue, ticket = ++state.ticket,
                    look = k, goal = i, from = f.door, to = f.door, epoch = state.zones,
                    paid = true, wants = 1, since = state.tick, along = k * ParkSession.Pitch
                });
            var trial = new ParkSession(site, state);
            if (trial.QueuePlaces(i) != line)
            {
                Fault($"{key} · file prévue de {line} places, {trial.QueuePlaces(i)} disponibles");
                yield break;
            }
            int faults = report.defauts.Count;
            game.ReviewQueue(trial);
            try { yield return CheckPlatform(trial, i, mode, key); }
            finally { game.ReviewQueue(null); }
            if (shorten && faults == report.defauts.Count)
                Checked($"{key} · {line} embarqués sur {trial.Slots(i)} places physiques");
        }

        IEnumerator CheckPlatform(ParkSession sim, int i, string mode, string key)
        {
            var f = sim.Site.facilities[i];
            var world = game.World;
            FrameRide(f);
            yield return WaitForGround();
            yield return new WaitForSecondsRealtime(.55f); // let the scale animation finish
            var platform = world.ReviewPlatform(i, mode == "elevation" ? mode : "rotation");
            if (!platform) { Fault(key + " · support mobile absent"); yield break; }

            void Advance() { sim.Step(); world.Crowd.Capture(sim); }
            for (int t = 0; t < 120 * ParkSession.Hz && sim.State.facilities[i].runUntil == 0; t++)
                Advance();
            var riders = sim.Visitors.Where(v => v.goal == i && v.phase == Phase.Ride).ToArray();
            Value(key + " · capacité", sim.Slots(i));
            Value(key + " · embarqués", riders.Length);
            int expected = Math.Min(sim.Slots(i), sim.QueuePlaces(i));
            Value(key + " · attendus", expected);
            if (riders.Length == 0 || riders.Length != expected)
            {
                Fault($"{key} · file saturée, {riders.Length}/{expected} attendus à bord, {sim.Slots(i)} places physiques");
                yield break;
            }
            var bound = new Dictionary<int, Vector3>();
            float drift = 0;
            long start = sim.Tick, end = riders[0].until;
            int samples = 0;
            // Do not sample the interpolated access frame as an onboard pose.
            foreach (long at in new[] { start + 1, start + (end - start) / 8, (start + end) / 2, end - 1 })
            {
                while (sim.Tick < at) Advance();
                yield return null;
                yield return null;
                samples++;
                foreach (var passenger in riders)
                {
                    if (passenger.phase != Phase.Ride || !world.Crowd.ReviewPosition(passenger.id, out var pos))
                    {
                        Fault(key + " · passager absent du rendu");
                        continue;
                    }
                    var local = platform.InverseTransformPoint(pos);
                    if (bound.TryGetValue(passenger.id, out var first))
                        drift = Mathf.Max(drift, Vector3.Distance(first, local));
                    else bound[passenger.id] = local;
                }
                if (game.View.Width < 58)
                {
                    if (!Hud.TryCycleDial(i, out var rect, out float fraction, out float top, out bool blocked))
                        Fault(key + " · cadran invisible en vue rapprochée");
                    else
                    {
                        if (rect.yMax > top || blocked) Fault(key + " · cadran superposé à un passager ou une commande");
                        if (Mathf.Abs(fraction - (sim.Tick - start) / (float)(end - start)) > .0051f)
                            Fault(key + " · jauge décalée du tour");
                    }
                }
                if (at == (start + end) / 2)
                {
                    // Simulation stopped at the crest. Let the walk-to-ride blend
                    // finish, then compare actual animation rows on two frames.
                    string Pose(Visitor v)
                    {
                        var requested = f.levels[v.level - 1].places[v.slot].pose;
                        return string.IsNullOrEmpty(requested) || requested == "marche" ? "debout" : requested;
                    }
                    float limit = Time.realtimeSinceStartup + 1;
                    var frames = new Dictionary<int, float>();
                    while (frames.Count < riders.Length && Time.realtimeSinceStartup < limit)
                    {
                        yield return null;
                        foreach (var passenger in riders)
                            if (world.Crowd.ReviewPose(passenger.id, Pose(passenger), out float frame))
                                frames[passenger.id] = frame;
                    }
                    yield return new WaitForSecondsRealtime(.16f);
                    int moving = 0;
                    foreach (var passenger in riders)
                    {
                        string pose = Pose(passenger);
                        if (!frames.TryGetValue(passenger.id, out float firstFrame) ||
                            !world.Crowd.ReviewPose(passenger.id, pose, out float lastFrame) ||
                            Mathf.Abs(lastFrame - firstFrame) < .001f)
                            Fault($"{key} · place {passenger.slot + 1} · geste absent ou figé · {pose}");
                        else moving++;
                    }
                    Value(key + " · gestes animés", moving);
                    Value(key + " · poses distinctes", riders.Select(Pose).Distinct().Count());
                    yield return Shot(key);
                }
            }
            Value(key + " · positions rendues", samples * bound.Count);
            Value(key + " · dérive mm", drift * 1000);
            if (!(drift <= .015f)) Fault($"{key} · écart au support {drift * 1000:0.0} mm");
            while (sim.Tick < end) Advance();
            yield return null;
            yield return null;
            if (Hud.TryCycleDial(i, out _, out _, out _, out _)) Fault(key + " · cadran restant à la sortie");
        }

        // Every way to touch the screen without buying, then the way that buys, once.
        IEnumerator Gestures()
        {
            var s = game.Session.State;
            // The hand hint answers to the finger too: the gesture starts beside it, on the map.
            Vector2 mid = new Vector2(Screen.width * .5f, Screen.height * .55f);
            for (int i = 0; i < 6 && Hud.BlocksWorld(mid); i++) mid.y -= Screen.height * .05f;
            if (Hud.BlocksWorld(mid)) Fault("L’interface couvre le milieu de la carte.");
            Vector3 from = game.View.Center;
            yield return Drag(mid, mid + new Vector2(-90, -130));
            if ((game.View.Center - from).magnitude < 1) Fault("Le glissement ne déplace pas la caméra.");
            if (Hud.IsOpen) Fault("Un glissement de caméra a ouvert une fiche.");
            else Checked("Le déplacement de la caméra n’ouvre et n’achète rien");
            yield return new WaitForSecondsRealtime(.2f);
            var home = Find("recentrer");
            if (home == null) Fault("Le bouton de recentrage n’apparaît pas après un déplacement.");
            else { yield return Click(Center(home)); yield return new WaitForSecondsRealtime(.5f); if (game.Away) Fault("Le recentrage ne ramène pas à l’entrée."); else Checked("Recentrage"); CheckDirection("après déplacement"); }
            yield return Wheel(mid);
            game.Recenter();
            yield return new WaitForSecondsRealtime(.4f);

            int gate = game.Session.Gate;
            Vector3 door = game.lens.WorldToScreenPoint(new Vector3(game.Session.Site.facilities[gate].x, 1.2f, game.Session.Site.facilities[gate].z));
            yield return Click(door);
            yield return new WaitForSecondsRealtime(.7f);
            if (Hud.Current != ParkHud.Page.Facility || Hud.Selection != gate) { Fault("Toucher un bâtiment n’ouvre pas sa fiche."); game.Select(gate); yield return new WaitForSecondsRealtime(.7f); }
            else Checked("Toucher un bâtiment ouvre sa fiche");
            yield return Shot("2-fiche");
            game.Session.State.coins = 100000;
            yield return new WaitForSecondsRealtime(.3f);
            var buy = Find("upgrade-1");
            long before = s.coins;
            int speed = s.facilities[gate].speed;
            Vector2 at = Center(buy);
            yield return Drag(at, at + new Vector2(0, 110));
            yield return Drag(at + new Vector2(0, 60), at);
            yield return Point(at, false, -120);
            yield return Point(at, false);
            if (s.facilities[gate].speed != speed) Fault("Un défilement a acheté une amélioration."); else Checked("Défiler sur un bouton d’achat n’achète rien");
            yield return new WaitForSecondsRealtime(.3f);
            buy = Find("upgrade-1");
            var offer = game.Session.Quote(Upgrade.Speed, gate);
            before = s.coins;
            yield return Click(Center(buy));
            yield return new WaitForSecondsRealtime(.25f);
            if (s.facilities[gate].speed != speed + 1) Fault("Le bouton d’achat ne répond pas."); else Checked("Un appui achète un seul niveau");
            if (s.coins < before - offer.Cost || s.coins > before - offer.Cost + 2000) Fault($"Solde incohérent après achat ({before} → {s.coins}, prix {offer.Cost}).");
            if (game.Purchase(offer)) Fault("Un devis périmé a été payé une seconde fois."); else Checked("Un devis déjà payé est refusé");
            yield return Click(new Vector2(Screen.width * .5f, Screen.height * .93f));
            yield return new WaitForSecondsRealtime(.3f);
            if (Hud.IsOpen) { Fault("Toucher en dehors ne ferme pas la fiche."); Hud.CloseSheet(); }
            else Checked("Toucher en dehors ferme la fiche");
            s.coins = before;
        }

        // ------------------------------------------------------------ the park grows with its buildings
        // Before: forest, nothing to see, nothing to touch. After: its own clearing, joined to the paths.
        IEnumerator Growth()
        {
            var g = game.Session;
            var site = g.Site;
            var ground = game.World.Land;
            Hud.CloseSheet();
            game.Recenter();
            yield return new WaitForSecondsRealtime(.5f);
            int next = -1;
            for (int i = 0; i < site.facilities.Length; i++)
            {
                if (g.Raised(i)) continue;
                var f = site.facilities[i];
                if (ground.At(ParkGround.Layer.Soil, f.x, f.z) < 0) Fault($"{f.label} · son terrain est déjà ouvert avant l’achat");
                if (f.zone < g.State.zones && (next < 0 || g.Quote(Upgrade.Level, i).Cost < g.Quote(Upgrade.Level, next).Cost)) next = i;
            }
            yield return Footing("au départ");
            if (next < 0) yield break;
            var at = site.facilities[next];
            var middle = new Vector3(at.x, 0, at.z);
            game.View.Limits = new Bounds(middle, Vector3.one * 400);
            game.View.Aim(middle, 34, true);
            yield return new WaitForSecondsRealtime(.5f);
            yield return Click(game.lens.WorldToScreenPoint(middle));
            yield return new WaitForSecondsRealtime(.4f);
            if (Hud.IsOpen) { Fault("La forêt répond au toucher : l’emplacement d’un futur bâtiment se devine."); Hud.CloseSheet(); }
            yield return Shot("2-terrain-avant");
            long kept = g.State.coins;
            g.State.coins = 1_000_000_000;
            if (!game.Purchase(g.Quote(Upgrade.Level, next))) Fault($"{at.label} · la première ouverture est refusée");
            g.State.coins = kept;
            yield return new WaitForSecondsRealtime(.45f);
            yield return Shot("2-terrain-pendant");
            yield return new WaitForSecondsRealtime(1.6f);
            for (int i = 0; i < 90 * ParkSession.Hz && g.Building(next); i++) g.Step();
            yield return new WaitForSecondsRealtime(.9f);
            yield return Shot("2-terrain-apres");
            var door = site.nodes[at.door];
            if (ground.At(ParkGround.Layer.Soil, at.x, at.z) > 0 || ground.Paved(door.x, door.z) > .1f) Fault($"{at.label} · le terrain ne s’est pas agrandi avec le bâtiment");
            else Checked("Le terrain s’agrandit avec chaque bâtiment ; avant l’achat, la forêt ne montre rien");
            yield return Footing("après une ouverture");
            game.Recenter();
            yield return new WaitForSecondsRealtime(.4f);
        }

        // Everyone who walks has a path, a waiting line or tarmac underfoot.
        IEnumerator Footing(string when)
        {
            var g = game.Session;
            var land = game.World.Land;
            int seen = 0;
            for (int n = 0; n < 12; n++)
            {
                foreach (var v in g.Visitors)
                {
                    if (v.phase != Phase.Walk || !game.World.Crowd.Position(v.id, out var p)) continue;
                    seen++;
                    bool inside = false;
                    foreach (var f in g.Site.facilities) inside |= Mathf.Abs(p.x - f.x) < f.width * .5f + .5f && Mathf.Abs(p.z - f.z) < f.depth * .5f + .5f;
                    for (int i = 0; i < g.Site.facilities.Length; i++)
                    {
                        var f = g.Site.facilities[i];
                        if (f.role != "entrance" && g.Raised(i) && Mathf.Abs(p.x - f.x) < f.width * .5f - .2f && Mathf.Abs(p.z - f.z) < f.depth * .5f - .4f) Fault($"Sol {when} · un visiteur traverse {f.label}");
                    }
                    if (!inside && land.Paved(p.x, p.z) > .2f) Fault($"Sol {when} · un visiteur marche hors des chemins en {p.x:0.0}, {p.z:0.0}");
                }
                float gap = g.Clearance(g.Tick * ParkSession.StepSeconds, out string who);
                if (gap < 0) Fault($"Parking {when} · {who} se touchent");
                yield return new WaitForSecondsRealtime(.12f);
            }
            if (seen > 0) Checked($"Chacun marche sur un chemin dessiné, {when}");
        }

        // ------------------------------------------------------------ every sheet, every size
        int hitTargets, hitPoints, scrollTargets, visibleLabels, largeLabels;

        // Use the same UI Toolkit picking tree as a real pointer. Never invoke
        // the command here: purchases and profile changes have their own trials.
        void CheckTarget(VisualElement control, string where)
        {
            string key = control.name;
            if (!Shown(control)) { Fault($"{where} · commande disparue · {key}"); return; }
            var box = control.worldBound;
            if (Mathf.Min(box.width, box.height) < 43.4f)
                Fault($"{where} · cible trop petite · {key}");
            var root = control.panel.visualTree.worldBound;
            foreach (var direction in new[] { Vector2.zero, Vector2.left, Vector2.right, Vector2.up, Vector2.down })
            {
                var at = box.center + direction * 18;
                var picked = control.panel.Pick(at);
                hitPoints++;
                if (!root.Contains(at) || picked == null || picked != control && !control.Contains(picked))
                    Fault($"{where} · cible non atteignable · {key} · {direction} · reçu {picked?.name}");
            }
            hitTargets++;
        }

        IEnumerator Reachable(string where, bool large)
        {
            if (Hud.LargeText != large || game.Preferences.largeText != large ||
                Hud.Screen_.ClassListContains("large-type") != large)
                Fault(where + " · réglage de taille de texte incohérent");
            var scroll = Hud.Sheet?.Q<ScrollView>();
            var start = scroll?.scrollOffset ?? Vector2.zero;
            var controls = Hud.Controls.Where(c => Shown(c) && c.Available).Cast<VisualElement>().ToList();
            Hud.Screen_.Query<Button>().ForEach(b => {
                if (b.enabledInHierarchy && Shown(b) && b.pickingMode == PickingMode.Position) controls.Add(b);
            });
            Hud.Screen_.Query<Label>().ForEach(label => {
                if (!Shown(label) || string.IsNullOrWhiteSpace(label.text)) return;
                visibleLabels++;
                if (Hud.LargeText) largeLabels++;
            });
            foreach (var control in controls)
            {
                if (scroll != null && scroll.contentContainer.Contains(control))
                {
                    var box = control.worldBound;
                    var window = scroll.contentViewport.worldBound;
                    if (box.yMin < window.yMin - .5f || box.yMax > window.yMax + .5f)
                    {
                        scroll.ScrollTo(control);
                        yield return null;
                        yield return null;
                        scrollTargets++;
                    }
                }
                CheckTarget(control, where);
            }
            if (scroll != null && scroll.scrollOffset != start)
            {
                scroll.scrollOffset = start;
                yield return null;
                yield return null;
            }
        }

        float TypeSize(string where, bool large)
        {
            var control = Find("texte-agrandi");
            var label = control?.Q<Label>(className: "option-label");
            var state = control?.Q<Label>(className: "switch");
            if (label == null || !Shown(label) || state == null || !Shown(state) ||
                state.text != (large ? "Oui" : "Non") || state.ClassListContains("on") != large ||
                Hud.LargeText != large || game.Preferences.largeText != large || !(label.resolvedStyle.fontSize > 0))
            {
                Fault(where + " · taille ou état du réglage Texte agrandi incorrect");
                return 0;
            }
            return label.resolvedStyle.fontSize;
        }

        IEnumerator Screens()
        {
            var saved = game.Preferences.largeText;
            try { yield return ScreenLayouts(); }
            finally
            {
                Hud.LargeText = game.Preferences.largeText = saved;
                game.KeepPreferences();
            }
        }

        IEnumerator ScreenLayouts()
        {
            int sheets = 0, layouts = 0;
            foreach (var (w, h) in new[] { (486, 864), (390, 844), (360, 640) })
            {
                yield return Size(w, h);
                float normal = 0;
                foreach (bool large in new[] { false, true })
                {
                    if (game.Preferences.largeText != large)
                        Fault($"Le réglage de texte n’a pas persisté en {w}×{h}");
                    string where = $"{w}×{h}{(large ? " texte agrandi" : "")}";
                    Hud.CloseSheet();
                    yield return SheetGone(where);
                    yield return new WaitForSecondsRealtime(.25f);
                    Inspect(where + " · carte");
                    // The ticket has two faces: 30 min on offer, then its running clock.
                    long through = game.Session.State.boostThrough;
                    foreach (long left in new[] { 0L, 29 * 60 + 59L, 9 * 60 + 5L })
                    {
                        game.Session.State.boostThrough = left == 0 ? 0 : game.Session.Tick + left * ParkSession.Hz;
                        yield return new WaitForSecondsRealtime(.3f);
                        Inspect($"{where} · ticket {(left == 0 ? "inactif" : "actif")}");
                        if (w == 390) yield return Shot($"8-ticket-{(large ? "grand" : "normal")}-{(left == 0 ? "inactif" : left > 600 ? "actif" : "fin")}");
                    }
                    game.Session.State.boostThrough = through;
                    yield return Reachable(where + " · carte", large);
                    layouts++;
                    game.View.Pan(new Vector2(200, 0));
                    yield return null; yield return null;
                    Inspect(where + " · carte déplacée");
                    game.Recenter();
                    var pages = new List<(string, Action)>();
                    foreach (int i in new[] { game.Session.Gate, Longest(), game.Session.Site.facilities.Length - 1 }.Distinct()) { int at = i; pages.Add(("fiche " + game.Session.Site.facilities[i].label, () => game.Select(at))); }
                    pages.Add(("parking", game.SelectParking));
                    if (game.Session.State.zones < game.Session.Site.zones.Length) pages.Add(("terrain", () => game.SelectZone(game.Session.State.zones)));
                    foreach (string id in new[] { "journal", "facilities", "bonus", "reglages" }) { string b = id; pages.Add((b, () => { Hud.CloseSheet(); Hud.Controls.First(c => c.name == b).Activate(); })); }
                    foreach (var (name, open) in pages)
                    {
                        open();
                        yield return new WaitForSecondsRealtime(.42f);
                        if (!Hud.IsOpen) { Fault($"{where} · {name} ne s’ouvre pas"); continue; }
                        Inspect($"{where} · {name}");
                        yield return Reachable($"{where} · {name}", large);
                        yield return Settle();
                        if (!game.Framed()) Fault($"{where} · {name} · le lieu n’est pas visible au-dessus de sa fiche");
                        sheets++;
                        if (name == "reglages")
                        {
                            float size = TypeSize(where, large);
                            Value($"commandes_texte_{w}_" + (large ? "agrandi" : "normal"), size);
                            if (!large) normal = size;
                            else if (!(size > normal)) Fault(where + " · la taille réelle du texte ne change pas");
                            yield return WheelOnSheet(where, w == 390 && !large ? "3-reglages" :
                                w == 360 && large ? "3-reglages-agrandis" : null);
                            // Switch from the actual settings page for the following
                            // pass and restore the normal setting before resizing.
                            yield return TapReview("texte-agrandi");
                            float after = TypeSize(where, !large);
                            if (large ? Mathf.Abs(after - normal) > .01f : !(after > size))
                                Fault(where + " · le toucher ne change pas le corps du texte");
                        }
                        else if (w == 390 && !large && name is "journal" or "parking") yield return Shot("3-" + name);
                        Hud.CloseSheet();
                        yield return new WaitForSecondsRealtime(.15f);
                    }
                }
            }
            Value("fiches contrôlées", sheets);
            Checked($"{sheets} fiches lues sur 3 formats, texte normal et agrandi");
            yield return SheetGone("zone sûre");
            yield return Size(390, 844);
            Hud.PreviewSafe(new Rect(0, 34, 390, 844 - 34 - 47));
            yield return null; yield return null;
            foreach (var c in Hud.Controls.Where(Shown))
            {
                var b = c.worldBound;
                var root = Hud.Screen_.panel.visualTree.worldBound;
                float top = b.yMin / root.height * 844, bottom = b.yMax / root.height * 844;
                if (top < 46.5f || bottom > 844 - 33.5f) Fault("Zone sûre · " + c.name + " passe sous l’encoche ou la barre du bas.");
            }
            Checked("Zone sûre avec encoche et barre du bas");
            yield return Reachable("zone sûre", false);
            if (layouts != 6 || hitTargets == 0 || hitPoints != hitTargets * 5 ||
                scrollTargets == 0 || largeLabels == 0 || visibleLabels <= largeLabels)
                Fault("Contrôle incomplet des textes, des cibles ou du défilement");
            Value("commandes_formats", layouts);
            Value("commandes_cibles", hitTargets);
            Value("commandes_points", hitPoints);
            Value("commandes_defilement", scrollTargets);
            Value("commandes_libelles", visibleLabels);
            Value("commandes_agrandis", largeLabels);
            Hud.PreviewSafe(null);
            yield return Size(486, 864);
        }

        // Settings has a long list even in a park with only one building. Drive the
        // input device, then compare the reported offset with an actual row position.
        IEnumerator WheelOnSheet(string where, string capture)
        {
            string key = "molette réglages · " + where;
            var view = Hud.Sheet?.Q<ScrollView>();
            var row = Find("renommer");
            if (Hud.Current != ParkHud.Page.Settings || view == null || row == null ||
                !(view.contentContainer.layout.height > view.contentViewport.layout.height + 1))
            {
                Fault(key + " · liste longue introuvable");
                yield break;
            }
            var park = game.Session;
            long coins = park.Coins;
            int gems = park.Wallet.gems, purchases = 0, faults = report.defauts.Count;
            float speed = game.Speed;
            void Count(ParkEvent e) { if (e.Kind == ParkEventKind.Purchased) purchases++; }
            game.Speed = 0; // keep unrelated sales out of the balance
            park.Changed += Count;
            try
            {
                if (capture != null) yield return Shot(capture);
                Vector2 at = Center(view.contentViewport);
                yield return Point(at, false); // UI Toolkit sends the wheel to the last pointer position
                Vector3 center = game.View.Center;
                float width = game.View.Width, drift = 0;
                float start = view.scrollOffset.y, top = row.worldBound.yMin;
                Value(key + " · avant", start);
                bool windows = Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor;
                float notch = windows && InputSystem.settings.scrollDeltaBehavior ==
                    InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange ? 120f : 1f;
                foreach (bool back in new[] { false, true })
                {
                    yield return Point(at, false, back ? notch : -notch);
                    yield return Point(at, false);
                    yield return null;
                    drift = Mathf.Max(drift, Mathf.Abs(game.View.Width - width), Vector3.Distance(center, game.View.Center));
                    float offset = view.scrollOffset.y;
                    Value(key + (back ? " · retour" : " · aller"), offset);
                    if (!(back ? Mathf.Abs(offset - start) < 1 : offset > start + 1) ||
                        !(Mathf.Abs((top - row.worldBound.yMin) - (offset - start)) < 2))
                        Fault(key + (back ? " · retour incorrect" : " · liste immobile ou décalée"));
                    if (Hud.Current != ParkHud.Page.Settings || view.panel == null || row.panel == null ||
                        game.Session != park || purchases != 0 || park.Coins != coins || park.Wallet.gems != gems)
                        Fault(key + " · changement de fiche, de profil ou de solde, ou achat");
                    if (!back && capture != null) yield return Shot(capture + "-defiles");
                }
                Value(key + " · dérive caméra m", drift);
                if (!(drift < .01f)) Fault(key + " · le monde bouge derrière la liste");
                if (faults == report.defauts.Count) Checked(key + " · aller et retour sans zoom ni achat");
            }
            finally
            {
                park.Changed -= Count;
                game.Speed = speed;
            }
        }

        int Longest() { int best = 0; var f = game.Session.Site.facilities; for (int i = 0; i < f.Length; i++) if (f[i].zone == 0 && f[i].label.Length + f[i].speedLabel.Length + f[i].fareLabel.Length > f[best].label.Length + f[best].speedLabel.Length + f[best].fareLabel.Length) best = i; return best; }

        void Inspect(string where)
        {
            var root = Hud.Screen_.panel.visualTree.worldBound;
            var view = Hud.Sheet?.Q<ScrollView>();
            var buttons = Hud.Controls.Where(Shown).ToList();
            bool sheet = Hud.IsOpen;
            var free = new List<HudControl>();
            foreach (var c in buttons)
            {
                var b = c.worldBound;
                bool scrolled = view != null && view.contentContainer.Contains(c);
                if (Mathf.Min(b.width, b.height) < 43.4f) Fault($"{where} · bouton {c.name} trop petit ({b.width:0} × {b.height:0})");
                if (!scrolled && (b.xMin < -.5f || b.xMax > root.width + .5f || b.yMin < -.5f || b.yMax > root.height + .5f)) Fault($"{where} · bouton {c.name} hors de l’écran");
                if (scrolled && (b.xMin < view.worldBound.xMin - 1 || b.xMax > view.worldBound.xMax + 1)) Fault($"{where} · bouton {c.name} coupé sur le côté");
                if (!scrolled) free.Add(c);
            }
            for (int i = 0; i < free.Count; i++)
                for (int j = i + 1; j < free.Count; j++)
                {
                    if (sheet && (free[i].name == "piece" || free[j].name == "piece")) continue;
                    var a = free[i].worldBound; var b = free[j].worldBound;
                    float x = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), y = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                    if (x > 1 && y > 1) Fault($"{where} · {free[i].name} et {free[j].name} se chevauchent");
                }
            // Under the name: stars, level and four figures. A sentence there repeats the row below it.
            Hud.Sheet?.Q(className: "hero")?.Query<Label>().ForEach(l =>
            {
                if (Shown(l) && l.text.Length > 0 && !l.ClassListContains("title") && !l.ClassListContains("eyebrow") && !l.ClassListContains("metric-key") && !l.ClassListContains("metric-value"))
                    Fault($"{where} · texte de trop dans l’en-tête « {l.text} »");
            });
            Hud.Screen_.Query<Label>().ForEach(l =>
            {
                if (!Shown(l) || string.IsNullOrEmpty(l.text)) return;
                if (System.Text.RegularExpressions.Regex.IsMatch(l.text, @"^\s*[−–-]\s*\d|[Ii]l (te )?manque")) Fault($"{where} · différence de prix affichée « {l.text} », la personne n’en veut jamais");
                var box = l.contentRect;
                bool wrap = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                var need = l.MeasureTextSize(l.text, wrap ? box.width + 1 : 0, wrap ? VisualElement.MeasureMode.Exactly : VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                if (!wrap && need.x > box.width + .6f) Fault($"{where} · texte coupé « {l.text} » ({need.x:0} pour {box.width:0})");
                if (need.y > box.height + 4) Fault($"{where} · texte trop haut « {l.text} » ({need.y:0} pour {box.height:0})");
                for (var p = l.parent; p != null && p != Hud.Screen_; p = p.parent)
                    if (p is HudControl && (l.worldBound.xMin < p.worldBound.xMin - 1.5f || l.worldBound.xMax > p.worldBound.xMax + 1.5f || l.worldBound.yMin < p.worldBound.yMin - 1.5f || l.worldBound.yMax > p.worldBound.yMax + 1.5f)) Fault($"{where} · « {l.text} » dépasse du bouton {p.name}");
            });
            foreach (var c in buttons) Lettering(where, c);
            if (sheet && Hud.Sheet != null)
            {
                float share = Hud.Sheet.worldBound.height / root.height;
                if (share > .745f) Fault($"{where} · la fiche couvre {share:P0} de l’écran");
            }
        }

        // The ink of a button, not its boxes: a label can fit its own box and still run over the icon beside it.
        const float InkMargin = 3, InkGap = 2;
        internal int letteredButtons;

        static Rect Ink(Label l)
        {
            var box = l.contentRect;
            bool wrap = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
            var size = l.MeasureTextSize(l.text, wrap ? box.width : 0, wrap ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            string align = l.resolvedStyle.unityTextAlign.ToString();
            float x = align.EndsWith("Center") ? box.center.x - size.x * .5f : align.EndsWith("Right") ? box.xMax - size.x : box.xMin;
            float y = align.StartsWith("Middle") ? box.center.y - size.y * .5f : align.StartsWith("Lower") ? box.yMax - size.y : box.yMin;
            return l.LocalToWorld(new Rect(x, y, size.x, size.y));
        }

        void Lettering(string where, HudControl c)
        {
            var labels = c.Query<Label>().ToList().Where(l => Shown(l) && !string.IsNullOrWhiteSpace(l.text)).ToList();
            if (labels.Count == 0) return;
            letteredButtons++;
            var face = c.Face.worldBound;
            var icons = c.Query<HudIcon>().ToList().Where(Shown).Select(i => i.worldBound).ToList();
            var lines = c.Ornaments.Select(f => c.Face.LocalToWorld(f())).ToList();
            static float Apart(Rect a, Rect b) => Mathf.Max(Mathf.Max(a.xMin, b.xMin) - Mathf.Min(a.xMax, b.xMax), Mathf.Max(a.yMin, b.yMin) - Mathf.Min(a.yMax, b.yMax));
            var inks = labels.Select(Ink).ToList();
            for (int i = 0; i < labels.Count; i++)
            {
                var ink = inks[i];
                string what = $"{where} · bouton {c.name} · « {labels[i].text} »";
                if (ink.xMin < face.xMin + InkMargin || ink.xMax > face.xMax - InkMargin) Fault($"{what} touche le bord ({ink.xMin - face.xMin:0.0} et {face.xMax - ink.xMax:0.0} px de marge)");
                foreach (var icon in icons) if (Apart(ink, icon) < InkGap) Fault($"{what} touche l’icône ({Apart(ink, icon):0.0} px)");
                foreach (var line in lines) if (Apart(ink, line) < InkMargin) Fault($"{what} touche une décoration ({Apart(ink, line):0.0} px)");
                for (int j = i + 1; j < labels.Count; j++)
                {
                    float x = Mathf.Min(ink.xMax, inks[j].xMax) - Mathf.Max(ink.xMin, inks[j].xMin), y = Mathf.Min(ink.yMax, inks[j].yMax) - Mathf.Max(ink.yMin, inks[j].yMin);
                    if (x > 1 && y > 5) Fault($"{what} recouvre « {labels[j].text} »");
                }
            }
            // A ticket: both lines sit in the middle of what the perforation leaves.
            if (lines.Count == 1 && labels.Count > 1)
            {
                float middle = (lines[0].xMax + face.xMax) * .5f;
                foreach (var ink in inks) if (Mathf.Abs(ink.center.x - middle) > 2.5f) Fault($"{where} · bouton {c.name} · texte décentré de {ink.center.x - middle:0.0} px");
            }
        }

        // The settings button shows the finished park, then gives the player's own one back untouched.
        IEnumerator Showcase()
        {
            IEnumerator Toggle()
            {
                Hud.CloseSheet();
                yield return new WaitForSecondsRealtime(.3f);
                foreach (string id in new[] { "reglages", "maximum" })
                {
                    var c = Hud.Controls.LastOrDefault(x => x.name == id && Shown(x));
                    if (c == null) { Fault($"Le bouton {id} est introuvable."); yield break; }
                    c.Activate();
                    yield return new WaitForSecondsRealtime(.42f);
                }
            }
            string Disk() => string.Join("|", Directory.GetFiles(game.Folder, "*.sav", SearchOption.AllDirectories).OrderBy(f => f).Select(f => f + File.GetLastWriteTimeUtc(f).Ticks));
            var mine = game.Session;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            yield return Toggle();
            Value("ouverture tout au maximum ms", clock.ElapsedMilliseconds);
            var g = game.Session;
            var site = g.Site;
            bool all = game.Maximum && g != mine && g.State.zones == site.zones.Length && g.State.parkingLevel == site.parking.levels.Length;
            for (int i = 0; i < site.facilities.Length; i++)
                foreach (var kind in new[] { Upgrade.Level, Upgrade.Speed, Upgrade.Fare }) all &= g.Quote(kind, i).Max;
            if (!all) Fault("« Tout au maximum » laisse des niveaux à acheter.");
            if (g.Visitors.Count < 20) Fault("« Tout au maximum » ouvre un parc presque vide.");
            string disk = Disk();
            game.Save(false);
            yield return new WaitForSecondsRealtime(11);     // longer than the automatic save
            yield return Shot("3-tout-au-maximum");
            if (Disk() != disk) Fault("« Tout au maximum » écrit dans une sauvegarde.");
            yield return Toggle();
            if (game.Maximum || game.Session != mine) Fault("La partie du joueur n’est pas rendue après « Tout au maximum »."); else if (all) Checked("Tout au maximum depuis les réglages, sans toucher aux sauvegardes, puis retour à la partie");
        }

        // ------------------------------------------------------------ saves
        IEnumerator Saves()
        {
            game.Save(false);
            string before = JsonUtility.ToJson(game.Session.State);
            int gate = game.Session.Gate;
            int look = game.Session.State.facilities[gate].speed;
            game.SwitchProfile();
            yield return new WaitForSecondsRealtime(.3f);
            if (!game.Session.Unlimited) Fault("Le profil Essai ne s’ouvre pas.");
            game.Session.State.facilities[gate].fare = 2;
            game.SwitchProfile();
            var after = JsonUtility.FromJson<ParkState>(before);
            var now = game.Session.State;
            bool same = now.facilities[gate].speed == look && now.facilities[gate].fare == after.facilities[gate].fare && now.served >= after.served && now.visitors.Count > 0 && Math.Abs(now.tick - after.tick) < 60;
            if (game.Session.Unlimited || !same) Fault("La partie normale n’est pas reprise à l’identique après l’Essai."); else Checked("Deux profils indépendants, partie reprise avec ses visiteurs");
            yield return Showcase();
            string slot = Path.Combine(game.Folder, "partie");
            // Exclusively lock the two draft names in the isolated review profile. Never alter a committed save.
            var kept = game.Session;
            int gems = kept.Wallet.gems;
            long coins = kept.Coins;
            const string fakeId = "preuve-ecriture-refusee";
            FileStream Lock(string name) => new FileStream(Path.Combine(slot,name),FileMode.CreateNew,
                FileAccess.Write,FileShare.None,128,FileOptions.DeleteOnClose);
            using (var a=Lock("parc-a.sav.tmp"))
            using (var b=Lock("parc-b.sav.tmp"))
            {
                expectLockedDraft=true;
                try
                {
                    bool ok = Tycoon.Commerce.WalletTransaction.Try(kept,kept,
                        (Tycoon.Commerce.GuestWallet wallet,ref long cash)=>wallet.DeliverVerified("gems_25",fakeId),
                        ()=>game.Save(false));
                    if (ok || kept.Wallet.gems!=gems || kept.Wallet.orders.Contains(fakeId) || kept.Coins!=coins ||
                        string.IsNullOrEmpty(game.SaveError)) Fault("Un achat a persisté malgré une écriture refusée.");
                    else Checked("Échec du disque simulé, joyaux et identifiant de commande annulés ensemble");
                    game.ResetProfile();
                    if (game.Session!=kept || game.Session.Wallet.gems!=gems || game.Session.Coins!=coins)
                        Fault("Un effacement non enregistré a remplacé le parc.");
                    else Checked("Réinitialisation annulée si la sauvegarde ne peut pas être écrite");
                }
                finally { expectLockedDraft=false; }
            }
            if (!game.Save(false) || game.SaveError!="") Fault("L’enregistrement ne reprend pas une fois le dossier libéré.");
            else Checked("Sauvegarde rétablie dès la libération du dossier");
            int saves = Directory.GetFiles(slot, "*.sav").Length;
            if (saves == 0) Fault("Aucune sauvegarde écrite."); else Checked("Sauvegarde écrite et relue");
        }

        // ------------------------------------------------------------ the rare states of the screens
        IEnumerator States()
        {
            var s = game.Session.State;
            void Press(string id) { var c = Hud.Controls.LastOrDefault(x => x.name == id && Shown(x)); if (c == null) Fault($"Le bouton {id} est introuvable."); else c.Activate(); }
            foreach (var (w, h, large) in new[] { (390, 844, false), (360, 640, true) })
            {
                yield return Size(w, h);
                Hud.LargeText = game.Preferences.largeText = large;
                string where = $"{w}×{h}{(large ? " texte agrandi" : "")}";
                Hud.CloseSheet();
                yield return new WaitForSecondsRealtime(.2f);

                long kept = s.coins;
                s.coins = 0;
                int gate = game.Session.Gate;
                game.Select(gate);
                yield return new WaitForSecondsRealtime(.42f);
                Inspect(where + " · solde vide");
                if (!large) yield return Shot("3-solde-vide");
                int level = s.facilities[gate].speed;
                var buy = Find("upgrade-1");
                if (buy != null) yield return Click(Center(buy));
                if (s.facilities[gate].speed != level || s.coins < 0) Fault("Un achat est passé sans argent."); else if (!large) Checked("Sans argent, rien ne s’achète, et le bouton montre seulement le prix");
                s.coins = kept;
                Hud.CloseSheet();
                yield return new WaitForSecondsRealtime(.2f);

                game.Recenter();
                for (int i = 0; i < 200 && !game.Session.Visitors.Any(v => v.goal == 0 && !v.leaving); i++) yield return new WaitForSecondsRealtime(.05f);
                game.Follow(0);
                yield return new WaitForSecondsRealtime(.8f);
                Inspect(where + " · suivi");
                if (!game.Following) Fault("Le suivi d’un visiteur ne démarre pas.");
                Vector2 mid = new Vector2(Screen.width * .5f, Screen.height * .5f);
                yield return Drag(mid, mid + new Vector2(80, 90));
                if (game.Following) { Fault("Le glissement ne quitte pas le suivi."); game.StopFollow(); } else if (!large) Checked("Suivre un visiteur, puis reprendre la main en glissant");
                game.Recenter();
                yield return new WaitForSecondsRealtime(.3f);     // the finger is up before the next press

                foreach (string id in new[] { "renommer", "reinitialiser" })
                {
                    Press("reglages");
                    yield return new WaitForSecondsRealtime(.3f);
                    Press(id);
                    yield return new WaitForSecondsRealtime(.42f);
                    Inspect($"{where} · {id}");
                    if (id == "reinitialiser" && s.tick == 0) Fault("La partie est effacée sans confirmation.");
                    Hud.Back();
                    yield return new WaitForSecondsRealtime(.3f);
                    if (Hud.Current != ParkHud.Page.Settings) Fault($"{where} · {id} · le retour ne ramène pas aux réglages");
                    Hud.CloseSheet();
                    yield return SheetGone($"{where} · {id}");
                    yield return new WaitForSecondsRealtime(.2f);
                }
            }
            Value("fermeture de fiche · attente max ms", slide * 1000);
            Value("fermeture de fiche · images", slideFrames);
            Hud.LargeText = game.Preferences.largeText = false;
            if (game.Session.State != s) Fault("La partie a changé pendant la visite des réglages."); else Checked("Renommer et réinitialiser demandent une confirmation, le retour fonctionne");
            yield return Size(486, 864);
        }

        // ------------------------------------------------------------ the finished park
        IEnumerator Wheel(Vector2 mid)
        {
            float width = game.View.Width;
            int before = report.defauts.Count;
            foreach (float notch in new[] { 1f, 120f })
            {
                yield return Point(mid, false, notch);
                yield return Point(mid, false);
                Value($"Largeur après un cran {notch}", game.View.Width);
                if (game.View.Width > width * .9f) Fault($"Zoom avant imperceptible · molette {notch}");
                yield return Point(mid, false, -notch);
                yield return Point(mid, false);
                CheckDirection("dézoom");
                if (Mathf.Abs(game.View.Width - width) > .1f) Fault($"Zoom arrière incorrect · molette {notch}");
            }
            if (report.defauts.Count == before) Checked("Zoom dans les deux sens · molette 1 et 120");
        }

        IEnumerator Full()
        {
            game.SwitchProfile();
            var g = game.Session;
            var s = g.State;
            // Bought one by one like a player would, land and car park included: no shortcut in the state.
            int most = 0, done = 0, all = g.Site.zones.Length + g.Site.parking.levels.Length;
            foreach (var f in g.Site.facilities) { all += f.levels.Length; most = Math.Max(most, f.levels.Length); }
            int Reached() { int n = s.zones + s.parkingLevel; foreach (var f in s.facilities) n += f.level; return n; }
            int lot = 0;
            var tested = new HashSet<int>();
            for (int round = 0; round < 4000 && (done = Reached()) < all; round++)
            {
                if (s.parkingLevel != lot) { lot = s.parkingLevel; yield return CarPark(lot); }
                // Capture each simple platform in service before buying its larger successors.
                for (int i = 0; i < s.facilities.Length; i++)
                {
                    var f = g.Site.facilities[i];
                    if (!f.batch || s.facilities[i].level != 1 || g.Building(i) || !tested.Add(i)) continue;
                    float speed = game.Speed;
                    game.Speed = 0;
                    yield return WaitForGround();
                    yield return RideView(g, i, "3-ouverture-" + f.id);
                    game.Speed = speed;
                }
                // A ride can outlast an extension of the car park.
                if (s.parkingLevel != lot) { lot = s.parkingLevel; yield return CarPark(lot); }
                int low = most;
                for (int i = 0; i < s.facilities.Length; i++) if (g.Site.facilities[i].zone < s.zones) low = Math.Min(low, s.facilities[i].level);
                bool bought = false;
                if (s.zones < g.Site.zones.Length) { var o = g.Quote(Upgrade.Zone, s.zones); if (o.Available) bought = g.Buy(o); }
                if (s.parkingLevel < g.Site.parking.levels.Length) { var o = g.Quote(Upgrade.Parking, 0); if (o.Available) bought |= g.Buy(o); }
                for (int i = 0; i < s.facilities.Length; i++)
                {
                    if (s.facilities[i].level > low) continue;
                    if (s.facilities[i].level == 1 && g.Site.facilities[i].batch && !tested.Contains(i)) continue;
                    var offer = g.Quote(Upgrade.Level, i);
                    if (offer.Available) bought |= g.Buy(offer);
                }
                for (int k = 0; k < (bought ? 30 : 60); k++) g.Step();
                if (round % 4 == 0) yield return null;
            }
            foreach (var (facility, i) in g.Site.facilities.Select((f, index) => (f, index)))
                if (facility.batch && facility.openLevel <= 1 && !tested.Contains(i))
                    Fault("Premier cycle non observé · " + facility.label);
            if (done < all) Fault($"Parc complet inachevé : {done} achats sur {all} en passant par les boutiques du jeu.");
            for (int i = 0; i < 150 * ParkSession.Hz; i++) { g.Step(); if (i % 600 == 0) yield return null; }
            for (int i = 0; i < 40; i++) { g.Step(); game.World.Crowd.Capture(g); }
            yield return new WaitForSecondsRealtime(1.5f);
            Value("visiteurs du parc complet", g.Visitors.Count);
            Checked("Tous les niveaux construits jusqu’au dernier dans le vrai lecteur");
            yield return CarPark(s.parkingLevel);
            foreach (var pair in parkingChecks)
            {
                string key = $"parking_vue_N{pair.Key}_";
                Value(key + "pas", pair.Value.steps);
                Value(key + "pas_proches", pair.Value.close);
                Value(key + "minimum_mm", pair.Value.least * 1000);
                Value(key + "capture_mm", pair.Value.shot * 1000);
            }
            yield return Footing("parc complet");
            yield return Settle();
            yield return Shot("4-parc-complet");
            if (g.CanStartSeason)
            {
                foreach (var (w, h) in new[] { (486, 864), (390, 844), (360, 640) })
                {
                    yield return Size(w,h);
                    Hud.LargeText = game.Preferences.largeText = true;
                    yield return TapReview("journal");
                    yield return TapReview("saison");
                    if (Hud.Current != ParkHud.Page.Season) Fault("Confirmation de saison inaccessible.");
                    Inspect("saison en grands caractères " + w);
                    yield return Shot("4-saison-" + w);
                    yield return TapReview("annuler-saison");
                    Hud.CloseSheet();
                    yield return new WaitForSecondsRealtime(.25f);
                }
                Hud.LargeText = game.Preferences.largeText = false;
                yield return Size(486,864);
            }
            game.Select(g.Site.facilities.Length - 1);
            yield return new WaitForSecondsRealtime(.5f);
            Inspect("fiche au maximum");
            yield return Settle();
            if (!game.Framed()) Fault("Fiche au maximum · le lieu n’est pas visible");
            yield return Shot("4-maximum");
            Hud.CloseSheet();
            yield return new WaitForSecondsRealtime(.25f);
            game.View.Aim(new Vector3(0, 0, (g.Site.zones[0].z1 + g.Site.zones[^1].z1) * .5f), 66, true);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("5-vue-large");
            yield return Country("complet");
            yield return Audience("parc complet", "6-tribune");
            // Where the road leaves the park: it has to turn away, with its lanes, its trees and its cars.
            var way = g.Site.parking;
            game.View.Aim(new Vector3(-way.bendFrom - (way.bendFrom > 0 ? way.bendRadius * .3f : 0), 0, way.roadZ - 4), 46, true);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("5-route");
            int busy = Array.FindIndex(g.Site.facilities, f => f.role == "activity" && f.zone == 0);
            var at = g.Site.facilities[Math.Max(0, busy)];
            game.View.Aim(new Vector3(at.x, 0, at.z), 17, true);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("6-pres");
            // The attraction the whole park is built towards, close enough to judge its model and its riders.
            float Bulk(FacilitySpec f) => f.role == "activity" ? f.width * f.depth * f.height : 0;
            int star = Array.FindIndex(g.Site.facilities, f => f.id == game.FeaturedActivity && f.role == "activity");
            if (star < 0)
            {
                star = 0;
                for (int i = 1; i < g.Site.facilities.Length; i++) if (Bulk(g.Site.facilities[i]) > Bulk(g.Site.facilities[star])) star = i;
            }
            Checked("Attraction vedette · " + g.Site.facilities[star].label);
            for (int i = 0; i < 120 * ParkSession.Hz && g.Visitors.Count(v => v.goal == star && v.phase == Phase.Ride) < 4; i++) { g.Step(); game.World.Crowd.Capture(g); if (i % 300 == 0) yield return null; }
            FrameRide(g.Site.facilities[star]);
            yield return new WaitForSecondsRealtime(1);
            yield return Shot("7-vedette");
            // At that distance a seated passenger is ten pixels tall: come as close as a player would.
            // Wait for riders to pass on the near side, away from the gate roof, where nothing stands in front of them.
            var vedette = g.Site.facilities[star];
            Vector3 seat = default;
            int group = 0;
            for (int i = 0; i < 180 * ParkSession.Hz && group < 3; i++)
            {
                g.Step(); game.World.Crowd.Capture(g);
                if (i % 300 == 0) yield return null;
                if (i % 10 != 0) continue;
                var riders = new List<Vector3>();
                foreach (var v in g.Visitors)
                    if (v.goal == star && v.phase == Phase.Ride && game.World.Crowd.Position(v.id, out var p) &&
                        p.z < vedette.z - vedette.depth * .12f && Mathf.Abs(p.x - vedette.x) < vedette.width * .32f) riders.Add(p);
                if (riders.Count <= group) continue;
                group = riders.Count;
                seat = Vector3.zero;
                foreach (var p in riders) seat += p / group;
            }
            if (group == 0) Fault("Vedette sans passager à l’image");
            else
            {
                game.View.Aim(new Vector3(seat.x, 0, seat.z + seat.y), 12, true);
                yield return new WaitForSecondsRealtime(.3f);
                yield return Shot("7-passagers");
            }
        }

        // Every level of the car park with its cars and its people, seen as the player sees it.
        readonly Dictionary<int, (int steps, int close, float least, float shot)> parkingChecks =
            new Dictionary<int, (int, int, float, float)>();

        IEnumerator CarPark(int level)
        {
            var g = game.Session;
            var p = g.Site.parking;
            var l = p.levels[level - 1];
            float least = 9;
            float Inspect()
            {
                float gap = g.Clearance(g.Tick * ParkSession.StepSeconds, out string who);
                least = Mathf.Min(least, gap);
                if (!(gap >= 0)) Fault($"Parking niveau {level} · {who} se touchent au pas {g.Tick}");
                return gap;
            }
            int steps = 60 * ParkSession.Hz;
            int close = 0;
            for (int i = 0; i < steps; i++)
            {
                g.Step();
                game.World.Crowd.Capture(g);
                // Clearance caps at nine metres, also when there was no pair to compare.
                if (Inspect() < 9) close++;
                if (i % 300 == 0) yield return null;
            }
            game.View.Aim(new Vector3(p.x + (l.west + l.east) * .5f, 0, p.z + 5 + (l.South + 7) * .5f), Mathf.Max(l.east - l.west + 5, (12 - l.South) * .72f, 24), true);
            yield return new WaitForSecondsRealtime(1.6f);
            for (int n = 0; n < 6; n++)
            {
                Inspect();
                yield return new WaitForSecondsRealtime(.1f);
            }
            if (g.State.cars.Count == 0) Fault($"Parking niveau {level} · aucune voiture");
            float previous = game.Speed;
            game.Speed = 0;
            try
            {
                long tick = g.Tick;
                float shot = Inspect();
                yield return Shot($"8-parking-{level:00}");
                if (g.Tick != tick || g.State.parkingLevel != level)
                    Fault($"Parking niveau {level} · simulation différente à la capture");
                // The last level may be visited twice. Keep the final image and both minima.
                if (parkingChecks.TryGetValue(level, out var earlier))
                {
                    steps += earlier.steps;
                    close += earlier.close;
                    least = Mathf.Min(least, earlier.least);
                }
                if (close == 0) Fault($"Parking niveau {level} · aucune paire à moins de 9 m pendant la minute");
                parkingChecks[level] = (steps, close, least, shot);
            }
            finally { game.Speed = previous; }
        }

        IEnumerator Load()
        {
            foreach (var (name, width) in new[] { ("proche", 33f), ("large", 66f) })
            {
                var home = game.Session.Site.zones[0];
                game.View.Aim(new Vector3(0, 0, (home.z0 + home.z1) * .5f), width, true);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                yield return new WaitForSecondsRealtime(.5f);
                var times = new List<float>();
                float until = Time.realtimeSinceStartup + 4;
                while (Time.realtimeSinceStartup < until) { times.Add(Time.unscaledDeltaTime * 1000); yield return null; }
                times.Sort();
                Value("image moyenne ms · vue " + name, times.Average());
                Value("image 95e centile ms · vue " + name, times[(int)(times.Count * .95f)]);
                if (times[(int)(times.Count * .95f)] > 16.6f) Fault($"Moins de 60 images par seconde en vue {name} ({times[(int)(times.Count * .95f)]:0.0} ms).");
            }
            Value("mémoire Mo", UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576f);
            Value("lots de foule", game.World.Crowd.Batches);
            Value("sons joués", game.Sound.Played);
            Value("rendu hors écran", Application.isBatchMode ? 1 : 0);
            Checked(Application.isBatchMode ? "Temps du lecteur hors écran, sans présentation à l’écran" :
                "Fluidité mesurée sur ce PC avec le parc complet");
        }

        // ------------------------------------------------------------ pictures
        // The camera follows the sheet while it opens: judge a view once it has been still for a moment, never later than 2.5 s.
        IEnumerator Settle()
        {
            float now = Time.realtimeSinceStartup, limit = now + 2.5f, since = now;
            Vector3 at = game.View.Center;
            float width = game.View.Width;
            while (now - since < .15f && now < limit)
            {
                yield return null;
                now = Time.realtimeSinceStartup;
                if ((game.View.Center - at).sqrMagnitude < 1e-4f && Mathf.Abs(game.View.Width - width) < .01f) continue;
                at = game.View.Center;
                width = game.View.Width;
                since = now;
            }
        }

        IEnumerator Size(int w, int h)
        {
            Screen.SetResolution(w, h, FullScreenMode.Windowed);
            for (int i = 0; i < 60 && (Screen.width != w || Screen.height != h); i++) yield return null;
            if (Screen.width != w || Screen.height != h) Fault($"Fenêtre {w}×{h} refusée ({Screen.width}×{Screen.height}).");
            yield return null; yield return null; yield return null;
        }

        // A dial belongs to the customer in front. Mark superimposed staff
        // for inspection without moving the dial or judging the whole pose.
        void ReviewCounterMasks()
        {
            var sim = game.Session;
            int gate = sim.Gate;
            var f = sim.Site.facilities[gate];
            int level = sim.State.facilities[gate].level;
            var team = game.World.ReviewTeam(f.id, level);
            if (team.Length == 0 || f.levels[level - 1].places?.Any(p => p.mode == "guichet") != true) return;
            const string key = "masques du guichet · ";
            // Same upper bound as cadrans_masquants in the workshop. Start
            // with a clear row, then a staffed one and an excessive offset.
            foreach (float width in new[] { 15f, 28f, 40f, 46f, 57.99f })
            foreach (float panel in new[] { 360f, 412f, 486f })
            {
                float u = panel / width, scale = Mathf.Clamp(28f / width, .62f, 1f);
                float half = ServiceDial.Diameter * .5f;
                float working = ParkHud.CounterLift(1.2f, u, scale);
                float far = ParkHud.CounterLift(2.5f, u, scale);
                if (ParkHud.CounterLift(0, u, scale) != 0 ||
                    Mathf.Abs((working + half * (1 - scale)) / u - 1.2f) > .001f ||
                    far < working || (far + half * (1 + scale)) / u > 20f * 58 / 360 + .001f)
                    Fault(key + $"enveloppe dépassée à {width} m sur {panel}");
            }
            var dials = Hud.ReviewCounterDials(gate).ToArray();
            Value(key + "cadrans", dials.Length);
            if (dials.Length == 0) { Fault(key + "aucun paiement visible"); return; }
            foreach (var dial in dials)
            {
                // Include actual panel scale. A transparent corner or a shadow is not the disc.
                if (!dial.CoversMark(dial.LocalToWorld(new Vector2(10, 9.5f))) ||
                    dial.CoversMark(dial.LocalToWorld(new Vector2(10, 19))) ||
                    dial.CoversMark(dial.LocalToWorld(Vector2.one))) Fault(key + "projection du cadran");
            }
            int flagged = 0, sampled = 0;
            var points = new Vector3[4];
            for (int j = 0; j < team.Length; j++)
            {
                string mark = key + "poste " + (j + 1);
                if (!game.World.Crowd.ReviewStaffMarks(gate, j, points)) { Fault(mark + " · pose absente"); continue; }
                int mask = 0;
                for (int k = 0; k < points.Length; k++)
                {
                    var p = game.lens.WorldToScreenPoint(points[k]);
                    if (!(p.z > 0 && p.x >= 0 && p.y >= 0 && p.x < Screen.width && p.y < Screen.height))
                    {
                        Fault(mark + " · repère hors champ");
                        continue;
                    }
                    var point = RuntimePanelUtils.ScreenToPanel(dials[0].panel, new Vector2(p.x, Screen.height - p.y));
                    if (dials.Any(d => d.CoversMark(point))) mask |= 1 << k;
                    sampled++;
                }
                Value(mark, mask);
                if (mask != 0) flagged++;
            }
            Value(key + "repères", sampled);
            Value(key + "postes signalés", flagged);
        }

        IEnumerator Shot(string name)
        {
            Texture2D t;
            if (Application.isBatchMode)
            {
                int w=Screen.width,h=Screen.height;
                var settings=game.document.panelSettings;
                var oldSurface=settings.targetTexture;
                var oldCamera=game.lens.targetTexture;
                bool clear=settings.clearColor;
                Color clearValue=settings.colorClearValue;
                var world=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
                var ui=RenderTexture.GetTemporary(w,h,24);
                var result=RenderTexture.GetTemporary(w,h,0);
                var blend=new Material(Resources.Load<Shader>("TycoonCommerce/ReadPanel"));
                settings.targetTexture=ui;
                settings.clearColor=true; settings.colorClearValue=Color.clear;
                game.lens.targetTexture=world;
                yield return null;
                yield return new WaitForEndOfFrame();
                var previous=RenderTexture.active;
                bool srgb=GL.sRGBWrite;
                try
                {
                    game.lens.Render();
                    if (name == "5-guichet") ReviewCounterMasks();
                    blend.SetTexture("_Hud",ui);
                    GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                    Graphics.Blit(world,result,blend);
                    RenderTexture.active=result;
                    t=new Texture2D(w,h,TextureFormat.RGB24,false);
                    t.ReadPixels(new Rect(0,0,w,h),0,0,false);
                }
                finally
                {
                    GL.sRGBWrite=srgb;
                    RenderTexture.active=previous;
                    game.lens.targetTexture=oldCamera;
                    settings.targetTexture=oldSurface;
                    settings.clearColor=clear; settings.colorClearValue=clearValue;
                    RenderTexture.ReleaseTemporary(world);
                    RenderTexture.ReleaseTemporary(ui);
                    RenderTexture.ReleaseTemporary(result);
                    Destroy(blend);
                }
            }
            else
            {
                yield return new WaitForEndOfFrame();
                if (name == "5-guichet") ReviewCounterMasks();
                t = ScreenCapture.CaptureScreenshotAsTexture();
            }
            // A picture almost all of one colour means the camera is lost.
            var pixels = t.GetPixels32();
            var tones = new Dictionary<int, int>();
            int seen = 0;
            for (int i = 0; i < pixels.Length; i += 97) { var c = pixels[i]; int k = c.r >> 4 << 8 | c.g >> 4 << 4 | c.b >> 4; tones[k] = tones.TryGetValue(k, out int n) ? n + 1 : 1; seen++; }
            if (!Hud.IsOpen && tones.Values.Max() > seen * .72f) Fault($"Vue {name} · une seule couleur remplit l’image, la caméra est perdue");
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }
    }
}
#endif
