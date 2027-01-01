#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Direction = UnityEngine.UIElements.NavigationMoveEvent.Direction;

namespace Snowlift.Tests
{
    public sealed class HudSettings21Play
    {
        sealed class Clock : IValleyClock { public long Seconds => 1800000000; }

        static VisualElement Pick(VisualElement root, string id)
        {
            var control = root.Q(id);
            Assert.NotNull(control, id);
            var bounds = control.worldBound;
            Assert.GreaterOrEqual(bounds.width, 43.9f, id);
            Assert.GreaterOrEqual(bounds.height, 43.9f, id);
            Assert.AreSame(control, root.panel.Pick(bounds.center), id + " " + bounds);
            return control;
        }

        static void Press(VisualElement control, KeyCode key)
        {
            Assert.AreSame(control, control.panel.focusController.focusedElement, control.name);
            char character = key == KeyCode.Space ? ' ' : '\r';
            using (var down = KeyDownEvent.GetPooled(character, key, EventModifiers.None)) control.SendEvent(down);
            using (var up = KeyUpEvent.GetPooled(character, key, EventModifiers.None)) control.SendEvent(up);
        }

        static void Navigate(VisualElement root, Direction direction)
        {
            var focused = root.panel.focusController.focusedElement as VisualElement;
            Assert.NotNull(focused, "Focus perdu dans le tiroir");
            using var move = NavigationMoveEvent.GetPooled(direction, EventModifiers.None);
            focused.SendEvent(move);
        }

        internal static void Click(VisualElement button)
        {
            var point = button.worldBound.center;
            Pointer(button, point, true);
            Pointer(button, point, false);
        }

        static void Pointer(VisualElement button, Vector2 point, bool pressed)
        {
            var e = new Event { mousePosition = point, type = pressed ? EventType.MouseDown : EventType.MouseUp,
                clickCount = 1, button = 0 };
            if (pressed)
            {
                using var down = PointerDownEvent.GetPooled(e);
                button.SendEvent(down);
            }
            else
            {
                using var up = PointerUpEvent.GetPooled(e);
                button.SendEvent(up);
            }
        }

        static void Scroll(VisualElement root)
        {
            var view = root.Q<ScrollView>();
            var point = view.contentViewport.worldBound.center;
            using var wheel = WheelEvent.GetPooled(new Event { type = EventType.ScrollWheel,
                mousePosition = point, delta = new Vector2(0, 40) });
            root.panel.Pick(point).SendEvent(wheel);
            if (view.contentContainer.layout.height > view.contentViewport.layout.height + 1)
                Assert.Greater(view.scrollOffset.y, 0, "Défilement des réglages");
            else Assert.AreEqual(0, view.scrollOffset.y, .01f, "Aucun défilement à vide");
        }

        [UnityTest]
        public IEnumerator RelachementCapturePuisDeplacementSansBoutonEtTabulationBreve()
        {
            yield return SceneManager.LoadSceneAsync("ValDesPins");
            yield return null;
            var host=Object.FindFirstObjectByType<StationEntrance>();
            host.enabled=false;
            host.ReducedMotion=true;
            var root=host.GetComponent<UIDocument>().rootVisualElement;
            var hud=host.Hud;
            var settings=Pick(root,"reglages");
            Click(settings);
            yield return null;yield return null;
            var music=Pick(root,"son");
            var cross=Pick(root,"fermer");
            Vector2 start=music.worldBound.center;
            Pointer(music,start,true);
            yield return null;
            Pointer(music,start,false);
            yield return null;
            Assert.IsFalse(host.MusicEnabled);
            // Appui bref, aucune NavigationMove dépendante du périphérique.
            using(var down=KeyDownEvent.GetPooled('\t',KeyCode.Tab,EventModifiers.None))music.SendEvent(down);
            using(var up=KeyUpEvent.GetPooled('\t',KeyCode.Tab,EventModifiers.None))music.SendEvent(up);
            yield return null;yield return null;
            Assert.IsNull(root.Q("sauver"));
            Assert.IsNull(root.Q("mouvements-reduits"));
            Assert.IsNull(root.Q("guide-reglages"));
            var next=root.Q("rappels") ?? root.Q("offres-carte") ?? root.Q("reinitialiser");
            Assert.NotNull(next,"Le réglage suivant doit être disponible.");
            Assert.AreSame(next, root.panel.focusController.focusedElement);
            Scroll(root);
            root.Q<ScrollView>().ScrollTo(next);
            yield return null;yield return null;
            var option=Pick(root,next.name);
            var from=option.worldBound.center;
            Pointer(option,from,true);
            yield return null;
            Pointer(option,from,false);
            yield return null;
            var at=cross.worldBound.center;
            var moveEvent=new Event { mousePosition=at,type=EventType.MouseMove,button=0 };
            using(var move=PointerMoveEvent.GetPooled(moveEvent))cross.SendEvent(move);
            Assert.IsFalse(root.Q("fiche").HasPointerCapture(PointerId.mousePointerId));
            Pointer(cross,at,true);
            yield return null;
            Pointer(cross,at,false);
            yield return null;yield return null;
            Assert.IsFalse(hud.IsOpen);
            Click(Pick(root,"reglages"));
            yield return null;yield return null;
            var opt=Pick(root,"son");opt.Focus();
            // Le retour est vu à la fois par le panneau et par la carte.
            Press(opt,KeyCode.Escape);
            hud.Escape();
            Assert.IsFalse(hud.IsOpen);
        }

        // Vraie scène et vraie sauvegarde sur une banque jetable. Les événements
        // sont distribués au panneau sans utiliser le périphérique de l'utilisateur.
        [UnityTest]
        public IEnumerator AutosaveFermerEnUnClicPuisRetrouverLePremierForfait()
        {
            yield return SceneManager.LoadSceneAsync("ValDesPins");
            yield return null;
            var host = Object.FindFirstObjectByType<StationEntrance>();
            host.enabled = false;
            var hud = host.Hud;
            var root = host.GetComponent<UIDocument>().rootVisualElement;
            var bank = Path.Combine(Path.GetTempPath(), "Snowlift-Hud21-" + Guid.NewGuid().ToString("N"));
            var clock = new Clock();
            try
            {
                host.AttachTestStorage(bank, clock);
                host.ReducedMotion = true;
                host.HintSeen = false;
                hud.LargeText = true;
                hud.ShowSettings();
                yield return null; yield return null;
                var close = Pick(root, "fermer").worldBound.center;
                Scroll(root);
                yield return null; yield return null;
                long revision = host.TestStorage.Revision;
                Assert.IsNull(root.Q("sauver"));
            Assert.IsNull(root.Q("mouvements-reduits"));
            Assert.IsNull(root.Q("guide-reglages"));
                host.TestAutosave();
                Assert.Greater(host.TestStorage.Revision, revision);
                Assert.IsFalse(host.StorageProblem);
                var persisted = host.TestStorage.ReadCopy(host.Simulation.Unlimited).options;
                Assert.IsTrue(persisted.reduced && persisted.largeText);
                Assert.IsFalse(persisted.hintSeen);
                yield return null;
                Assert.AreEqual(close, Pick(root, "fermer").worldBound.center);
                Click(Pick(root, "fermer"));
                Assert.IsFalse(hud.IsOpen, "Une seule pression doit suffire");
                Assert.IsTrue(hud.CapturesWorldInput, "Le geste ne doit pas parvenir à la carte");
                hud.Refresh();
                yield return null; yield return null;
                // Le repère « Forfaits » est proposé à l'ouverture d'une carrière
                // vierge sans confirmation ni appui d'enregistrement.
                hud.Update(Time.unscaledTimeAsDouble + 8);
                Assert.IsFalse(host.HintSeen);
                Assert.IsFalse(hud.IsOpen);
                // L'hôte est gelé. Comme ShowReceipts en partie, replacer le repère
                // après le retour du calque de carte et le recalcul de ses dimensions.
                yield return null; yield return null;
                Assert.Greater(root.Q(className: "base-layer").layout.height, 180);
                Assert.IsFalse(host.CameraMoved);
                hud.PlaceFirstTicket(root.worldBound.center);
                hud.Refresh();
                yield return null; yield return null;
                Assert.AreEqual("Forfaits", root.Q("premier-forfait").Q<Label>(className: "hint-label").text);
                var hint = Pick(root, "premier-forfait");
                host.TestAutosave();
                Assert.IsFalse(host.TestStorage.ReadCopy(host.Simulation.Unlimited).options.hintSeen);
                Click(hint);
                Assert.AreEqual(Facility.Tickets, hud.Selected);
                Assert.IsTrue(host.HintSeen);
                Assert.AreEqual(0, host.Simulation.SpentCents);
                host.TestCamera(0);
                var firstCenter = host.Field.Center;
                var firstCover = host.Field.Apron;
                yield return null; yield return null;
                var sheet = root.Q("fiche").worldBound;
                var apron = root.Q("fond-de-fiche").worldBound;
                Assert.GreaterOrEqual(apron.yMin, sheet.yMin - 1, "Le fond bleu dépasse la fiche à son ouverture");
                host.TestCamera(0);
                Assert.AreEqual(firstCover, host.Field.Apron, .005f, "La couverture doit être prête au premier rendu");
                Assert.Less(Vector3.Distance(firstCenter, host.Field.Center), .01f,
                    "Un second cadrage suit la coupe des mouvements réduits");
                hud.Back();
                host.TestCamera(0);
                hud.Refresh();
                yield return null; yield return null;
                Assert.AreEqual(DisplayStyle.None, hint.resolvedStyle.display);
                host.TestAutosave();
                host.AttachTestStorage(bank, clock);
                Assert.IsTrue(host.HintSeen && host.ReducedMotion && hud.LargeText);

                // Parcourir les réglages en sens inverse et revenir à la carte au clavier.
                double start = Time.unscaledTimeAsDouble;
                hud.Update(start);
                hud.Refresh();
                yield return null; yield return null;
                var gear = Pick(root, "reglages");
                gear.Focus();
                Press(gear, KeyCode.Space);
                yield return null; yield return null;
                Navigate(root, Direction.Previous);
                yield return null; yield return null;
                Assert.AreSame(Pick(root, "fermer"), root.panel.focusController.focusedElement);
                Navigate(root, Direction.Previous);
                yield return null; yield return null;
                Assert.AreSame(Pick(root, "reinitialiser"), root.panel.focusController.focusedElement);
                Press(Pick(root, "reinitialiser"), KeyCode.Return);
                yield return null; yield return null;
                var before = host.Simulation;
                Click(Pick(root, "annuler-reset"));
                yield return null; yield return null;
                Assert.AreSame(before, host.Simulation);
                Click(Pick(root, "fermer"));
                hud.Update(start + 9);
                hud.PlaceFirstTicket(root.worldBound.center);
                hud.Refresh();
                yield return null; yield return null;
                Assert.AreEqual(DisplayStyle.None, hint.resolvedStyle.display);
                Assert.IsTrue(host.HintSeen);
                Debug.Log($"SNOWLIFT PREMIER FORFAIT fermeture unique après sauvegarde automatique en {close}, état conservé.");
            }
            finally
            {
                host.DetachTestStorage();
                if (Directory.Exists(bank))
                {
                    foreach (var file in Directory.GetFiles(bank)) File.Delete(file);
                    Directory.Delete(bank);
                }
            }
        }

        sealed class Host : IValleyHost
        {
            public StationSimulation Simulation { get; } = new StationSimulation(unlimited: true);
            public string StationName { get; set; } = "Le Pré d’Iris";
            public bool MusicEnabled { get; set; } = true;
            public bool SoundEnabled { get; set; } = true;
            public float MusicVolume { get; set; } = .9f;
            public float SoundVolume { get; set; } = .1f;
            public bool ParticlesEnabled { get; set; } = true;
            public bool ReducedMotion { get; set; }
            public bool HintSeen { get; set; } = true;
            public bool CameraMoved => false;
            public int FollowId => 0;
            public int Stage => 21;
            public void SwitchProfile() => Assert.Fail("Bascule imprévue");
            public void Recenter() { }
            public void StopFollowing() { }
            public void FocusFacility(Facility f) { }
            public void Save() => Assert.Fail("Aucune sauvegarde manuelle attendue");
        }

        [UnityTest]
        public IEnumerator ClavierSonAutocarEtFermetureApresDefilement()
        {
            foreach (var size in new[] { new Vector2Int(360,640), new Vector2Int(390,844), new Vector2Int(853,480) })
            {
                var panel = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Snowlift/UI/Station.asset"));
                var target = new RenderTexture(size.x, size.y, 24);
                target.Create();
                panel.targetTexture = target;
                panel.scaleMode = PanelScaleMode.ConstantPixelSize;
                panel.scale = 1;
                var go = new GameObject("Banc des réglages");
                go.SetActive(false);
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = panel;
                go.SetActive(true);
                try
                {
                    yield return null;
                    foreach (bool large in new[] { false, true })
                    foreach (bool reduced in new[] { false, true })
                    {
                        var host = new Host { ReducedMotion = reduced };
                        using var hud = new ValleyHud(doc, host);
                        var root = doc.rootVisualElement;

                        hud.LargeText = large;
                        hud.Update(10);
                        hud.Refresh();
                        yield return null; yield return null;
                        var gear = Pick(root, "reglages");
                        gear.Focus();
                        Press(gear, KeyCode.Return);
                        hud.Update(10.3);
                        hud.Refresh();
                        yield return null; yield return null;
                        Assert.AreSame(Pick(root, "renommer"), root.panel.focusController.focusedElement);
                        Navigate(root, Direction.Next);
                        yield return null; yield return null;
                        Assert.AreSame(Pick(root, "illimite"), root.panel.focusController.focusedElement);
                        Navigate(root, Direction.Next);
                        yield return null; yield return null;
                        Assert.IsNull(root.Q("bus-200"));
                        Assert.AreSame(Pick(root, "son"), root.panel.focusController.focusedElement);
                        Press(Pick(root, "son"), KeyCode.Space);
                        Assert.IsFalse(host.MusicEnabled);
                        Assert.IsFalse(host.SoundEnabled);
                        Assert.AreEqual(.9f, host.MusicVolume);
                        Assert.AreEqual(.1f, host.SoundVolume);
                        Navigate(root, Direction.Next);
                        yield return null; yield return null;
                        Assert.IsNull(root.Q("sauver"));
            Assert.IsNull(root.Q("mouvements-reduits"));
            Assert.IsNull(root.Q("guide-reglages"));
                        Assert.AreSame(Pick(root, "fermer"), root.panel.focusController.focusedElement);
                        var clipped = root.Q("fiche").Query<Label>().ToList()
                            .Where(l => !string.IsNullOrEmpty(l.text) && l.worldBound.width > 0 && l.isElided)
                            .Select(l => l.text).ToArray();
                        Assert.IsEmpty(clipped, "Texte coupé " + string.Join(" / ", clipped));
                        var close = Pick(root, "fermer").worldBound.center;
                        Scroll(root);
                        yield return null; yield return null;

                        Assert.AreEqual(close, Pick(root, "fermer").worldBound.center);
                        // Même position et deux images distinctes comme dans le journal 17.
                        // Le texte agrandi remonte le bandeau, on vise alors son vrai centre.
                        var cross = Pick(root, "fermer");
                        var at = close;
                        Assert.AreSame(cross, root.panel.Pick(at));
                        Pointer(cross, at, true);
                        yield return null;
                        Pointer(cross, at, false);
                        Assert.IsFalse(hud.IsOpen);
                        hud.Update(10.5);
                        hud.Refresh();
                        yield return null; yield return null;
                        Assert.IsNull(root.Q("fiche"));
                        Pick(root, "reglages");
                        Debug.Log($"SNOWLIFT RÉGLAGES {size}, agrandi {large}, réduit {reduced}, clavier puis croix à {close}.");
                    }
                }
                finally
                {
                    go.SetActive(false);
                    Object.Destroy(go);
                    panel.targetTexture = null;
                    Object.Destroy(panel);
                    target.Release();
                    Object.Destroy(target);
                }
            }
        }
    }
}
#endif
