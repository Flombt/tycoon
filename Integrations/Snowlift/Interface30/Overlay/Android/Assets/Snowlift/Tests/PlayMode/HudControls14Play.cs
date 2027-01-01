#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Snowlift.Tests
{
    /// Panneau de production cloné en mémoire. Aucun profil ni réglage du joueur n'est modifié.
    public sealed class HudControls14Play
    {
        sealed class Host : IValleyHost
        {
            public StationSimulation Simulation { get; private set; }
            public string StationName { get; set; } = "Le Pré d’Iris";
            public bool MusicEnabled { get; set; } = true;
            public bool SoundEnabled { get; set; } = true;
            public float MusicVolume { get; set; } = .4f;
            public float SoundVolume { get; set; } = .6f;
            public bool ParticlesEnabled { get; set; } = true;
            public bool ReducedMotion { get; set; } = true;
            public bool HintSeen { get; set; } = true;
            public bool CameraMoved => true;
            public int FollowId => 0;
            public int Stage { get; set; }
            public void Load(long cents, bool trial = false)
            {
                var state = new StationSimulation(seedStation: false, unlimited: trial).Export();
                state.coinsCents = cents;
                state.tick = StationSimulation.FirstBonusAt;
                if (cents > 0) state.bonusOfferUntil = state.tick + StationSimulation.OfferWindow;
                Simulation = StationSimulation.Restore(state);
            }
            public void SwitchProfile() => Load(0, !Simulation.Unlimited);
            public void Recenter() { }
            public void StopFollowing() { }
            public void FocusFacility(Facility f) { }
            public void Save() { }
        }

        static VisualElement Touch(VisualElement root, string id)
        {
            var button = root.Q(id);
            Assert.IsNotNull(button, id);
            var rect = button.worldBound;
            Assert.GreaterOrEqual(rect.width, 43.9f, id);
            Assert.GreaterOrEqual(rect.height, 43.9f, id);
            Assert.IsTrue(root.worldBound.Contains(rect.center), id);
            Assert.AreSame(button, root.panel.Pick(rect.center), id);
            return button;
        }

        static void Send(VisualElement button)
        {
            Assert.IsNotNull(button);
            button.Focus();
            Assert.That(button.panel.focusController.focusedElement,Is.SameAs(button), button.name);
            using (var d = KeyDownEvent.GetPooled(' ', KeyCode.Space, EventModifiers.None)) button.SendEvent(d);
            using (var u = KeyUpEvent.GetPooled(' ', KeyCode.Space, EventModifiers.None)) button.SendEvent(u);
        }

        static void NoClipping(VisualElement root)
        {
            var hidden = root.Query<Label>().ToList()
                .Where(l => !string.IsNullOrEmpty(l.text) && l.worldBound.width > 0 && l.isElided)
                .Select(l => l.text).ToArray();
            Assert.IsEmpty(hidden, "Texte coupé  " + string.Join(" / ", hidden));
        }

        // Garder le réglage de production pour mesurer aussi les pixels arrondis
        // sur une surface de 390 points et la conversion des marges à l'échelle 2.
        [UnityTest]
        public IEnumerator M22_CommandesEtNomAuDessusDuClavier()
        {
            foreach (var size in new[] { new Vector2Int(360,640), new Vector2Int(390,844), new Vector2Int(720,1280) })
            {
                var panel = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Snowlift/UI/Station.asset"));
                var target = new RenderTexture(size.x, size.y, 24);
                target.Create();
                panel.targetTexture = target;
                var go = new GameObject("Marges et clavier");
                go.SetActive(false);
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = panel;
                go.SetActive(true);
                try
                {
                    yield return null;
                    var host = new Host { Stage = 22 };
                    host.Load(1000001, true);
                    using var hud = new ValleyHud(doc, host);
                    var root = doc.rootVisualElement;
                    float unit = size.x / root.worldBound.width;
                    float scale = size.x == 720 ? 2 : 1;
                    Assert.AreEqual(size.x / 360f, unit, .01f);
                    var cut = Rect.MinMaxRect(14 * scale * Screen.width / size.x, 42 * scale * Screen.height / size.y,
                        Screen.width * (1 - 12 * scale / size.x), Screen.height * (1 - 92 * scale / size.y));
                    var safe = Rect.MinMaxRect(14 * scale / unit, 92 * scale / unit,
                        (size.x - 12 * scale) / unit, (size.y - 42 * scale) / unit);
                    bool large = false;
                    float edge = safe.yMax;
                    Rect Check(string id)
                    {
                        var c = root.Q(id);
                        Assert.IsNotNull(c, id);
                        var r = c.worldBound;
                        var min = Mathf.Ceil(44 * unit - .001f);
                        Assert.GreaterOrEqual(r.width * unit + .01f, min, id);
                        Assert.GreaterOrEqual(r.height * unit + .01f, min, id);
                        Assert.IsTrue(safe.Contains(r.min + Vector2.one / unit) &&
                            safe.Contains(r.max - Vector2.one / unit), id + " " + r + " hors de " + safe);
                        Assert.LessOrEqual(r.yMax, edge + 1 / unit, id + " sous le clavier");
                        Assert.AreSame(c, root.panel.Pick(r.center), id + " centre " + r);
                        // Mesurer la commande, y compris les coins hors de sa face arrondie.
                        foreach (float dx in new[] { -1f, 1f })
                        foreach (float dy in new[] { -1f, 1f })
                        {
                            var corner = r.center + new Vector2(dx, dy) * (min * .5f - 1) / unit;
                            Assert.AreSame(c, root.panel.Pick(corner), id + " coin " + corner);
                        }
                        Debug.Log(System.FormattableString.Invariant($"M22_CIBLE,{size.x},{size.y},{large},{id},{unit:F3},{r.x:F2},{r.y:F2},{r.width:F2},{r.height:F2},{edge:F2}"));
                        return r;
                    }
                    IEnumerator Settle()
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            hud.Update(Time.unscaledTimeAsDouble);
                            hud.Refresh();
                            yield return null;
                        }
                    }
                    IEnumerator Header(string expected)
                    {
                        var title = root.Q("fiche").Q<Label>(className: "title");
                        Assert.AreEqual(expected, title.text);
                        var button = root.Q("ameliorer");
                        var view = root.Q<ScrollView>().contentViewport;
                        var initial = button.worldBound;
                        void CheckHeader()
                        {
                            var area = view.worldBound;
                            var label = title.worldBound;
                            var row = button.parent.worldBound;
                            var stamp = size + " · " + title.text + " · " + area;
                            Assert.IsFalse(title.isElided, stamp);
                            Assert.GreaterOrEqual(label.yMin, area.yMin - .1f, "Titre rogné " + stamp);
                            Assert.LessOrEqual(row.yMax, area.yMax + 1 / unit, "Ligne rognée " + stamp);
                            Assert.IsTrue(button.parent.ClassListContains("active-row"), stamp);
                            Assert.GreaterOrEqual(title.resolvedStyle.fontSize, large ? 24 : 21);
                            Debug.Log($"SNOWLIFT M22 {stamp} titre {label} première ligne {row}.");
                        }
                        CheckHeader();
                        // Laisser passer un rafraîchissement du service sans déplacer l'achat.
                        yield return Settle();
                        Assert.AreEqual(initial, button.worldBound);
                        if (!large) yield break;
                        float line = title.worldBound.height;
                        title.text = "Télécabine des Grandes Arolles";
                        yield return null; yield return null;
                        Assert.Greater(title.worldBound.height, line * 1.5f);
                        CheckHeader();
                    }
                    foreach (bool enlarged in new[] { false, true })
                    {
                        large = enlarged;
                        hud.LargeText = large;
                        edge = safe.yMax;
                        hud.PreviewInsets(cut);
                        yield return Settle();
                        var actual = root.Q("valley-hud").worldBound;
                        Assert.LessOrEqual((actual.min - safe.min).magnitude, 1.5f / unit);
                        Assert.LessOrEqual((actual.max - safe.max).magnitude, 1.5f / unit);
                        foreach (var id in new[] { "piece", "bonus", "carnet", "pistes", "reglages" }) Check(id);
                        hud.ShowService(Facility.Tickets);
                        yield return Settle();
                        Check("axe-vitesse"); Check("axe-tarif"); Check("fermer"); Check("ameliorer");
                        hud.ShowService(Facility.Turquoise);
                        yield return Settle();
                        Check("axe-principal"); Check("ameliorer");
                        yield return Header("Les Mélèzes");
                        hud.ShowBusStop();
                        yield return Settle();
                        Check("onglet-bus"); Check("onglet-autos"); Check("ameliorer");
                        yield return Header("Arrêt de bus");
                        hud.ShowOffice();
                        yield return Settle();
                        Check("office-1");
                        var scroll = root.Q<ScrollView>();
                        scroll.ScrollTo(root.Q("office-3"));
                        yield return Settle();
                        Check("office-3");
                        hud.ShowSettings();
                        yield return Settle();
                        Check("renommer"); Check("illimite");
                        root.Q<ScrollView>().ScrollTo(root.Q("son"));
                        yield return Settle();
                        Check("son"); Assert.IsNull(root.Q("bus-200"));
                        hud.ShowName();
                        hud.ShowMessage("Essai  ·  Argent illimité");
                        var field = root.Q<TextField>("nom-station");
                        foreach (int top in new[] { 320, 290, 255, 350, 414 })
                        {
                            edge = top * scale / unit;
                            hud.PreviewInsets(cut, Screen.height * (1 - top * scale / size.y));
                            field.value = "Texte <b>";
                            yield return Settle();
                            Assert.IsFalse(root.Q("valider").focusable);
                            var note = root.Q("conseil-nom").worldBound;
                            var entry = field.worldBound;
                            Assert.GreaterOrEqual(entry.yMin, safe.yMin - 1 / unit);
                            Assert.GreaterOrEqual(entry.height * unit + .01f, Mathf.Ceil(44 * unit - .001f));
                            Assert.GreaterOrEqual(note.yMin, entry.yMax - .1f);
                            Assert.LessOrEqual(note.yMax, root.Q("valider").worldBound.yMin + .1f);
                            field.value = "Pré de l’Érable";
                            yield return Settle();
                            Assert.IsTrue(root.Q("valider").focusable);
                            var yes = Check("valider");
                            var no = Check("annuler");
                            Assert.IsFalse(yes.Overlaps(no));
                        }
                        Send(root.Q("valider"));
                        yield return Settle();
                        Assert.AreEqual("Pré de l’Érable", host.StationName);
                        Assert.IsFalse(hud.EditingName);
                        edge = safe.yMax;
                        Check("piece");
                        hud.Back();
                        yield return Settle();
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
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator M14_ForfaitEtPanneauxAvecDevisEtOptions()
        {
            foreach (var size in new[] { new Vector2Int(360, 640), new Vector2Int(390, 844),
                                         new Vector2Int(853, 480) })
            foreach (int stage in new[] { 14, 21 })
            {
                var panel = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>(
                    "Assets/Snowlift/UI/Station.asset"));
                var target = new RenderTexture(size.x, size.y, 24);
                target.Create();
                panel.targetTexture = target;
                panel.scaleMode = PanelScaleMode.ConstantPixelSize;
                panel.scale = 1;
                var go = new GameObject("Banc des commandes");
                go.SetActive(false);
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = panel;
                go.SetActive(true);
                var host = new Host { Stage = stage };
                host.Load(1000001);
                ValleyHud hud = null;
                try
                {
                    yield return null;
                    hud = new ValleyHud(doc, host);
                    var root = doc.rootVisualElement;
                    Assert.IsNull(root.Q("nom"));
                    Assert.IsNull(root.Q("pause"));
                    Assert.IsNull(root.Q("vitesse"));

                    foreach (var layout in new[] { HudLayout.Forfait, HudLayout.Panneaux })
                    foreach (bool enlarged in new[] { false, true })
                    {
                        hud.Layout = layout;
                        hud.LargeText = enlarged;
                        hud.Update(Time.unscaledTimeAsDouble);
                        hud.Refresh();
                        yield return null;
                        yield return null;
                        var bonus = Touch(root, "bonus");
                        var carnet = Touch(root, "carnet");
                        Touch(root, "reglages");
                        var wallet = Touch(root, "piece");
                        Assert.IsFalse(bonus.worldBound.Overlaps(carnet.worldBound));
                        Assert.IsFalse(bonus.worldBound.Overlaps(wallet.worldBound));
                        Assert.AreEqual(stage >= 16, root.Q("pistes") != null);
                        if (stage >= 16) Touch(root, "pistes");
                        NoClipping(root);
                        Send(bonus);
                        yield return null;
                        yield return null;
                        Assert.IsTrue(hud.BonusOpen,$"{size} · {stage} · {layout} · agrandi {enlarged}");
                        Touch(root, "confirmer-bonus");
                        Assert.AreEqual(HudText.Cents(350001), root.Q<Label>(className: "quote-cost").text);
                        NoClipping(root);
                        Send(Touch(root, "fermer"));
                        Assert.IsFalse(hud.IsOpen);
                        Assert.AreEqual(0, host.Simulation.SpentCents);
                    }

                    if(size.y >= 640)
                    {
                        hud.Layout=HudLayout.Forfait;
                        var cut = Rect.MinMaxRect(12f*Screen.width/size.x, 34f*Screen.height/size.y,
                            Screen.width*(1-12f/size.x), Screen.height*(1-47f/size.y));
                        hud.PreviewInsets(cut, Screen.height*.435f);
                        hud.Update(Time.unscaledTimeAsDouble);
                        hud.Refresh();
                        yield return null;
                        yield return null;
                        var usable=root.Q("valley-hud").worldBound;
                        Assert.AreEqual(12,usable.xMin,1);
                        Assert.AreEqual(47,usable.yMin,1);
                        Assert.AreEqual(size.y-34,usable.yMax,1);
                        foreach(string id in new []{"bonus","piece","reglages","carnet"})
                        {
                            var r=Touch(root,id).worldBound;
                            Assert.IsTrue(usable.Contains(r.min+Vector2.one) && usable.Contains(r.max-Vector2.one),id);
                        }
                        hud.ShowName();
                        hud.Update(Time.unscaledTimeAsDouble);
                        hud.Refresh();
                        yield return null;yield return null;yield return null;
                        var entry=root.Q<TextField>("nom-station");
                        entry.value="Balises <b>";
                        yield return null;yield return null;
                        var note=root.Q("conseil-nom").worldBound;
                        var nameRect=entry.worldBound;
                        Assert.LessOrEqual(note.yMax,root.Q("valider").worldBound.yMin,"Le refus doit être lisible");
                        Assert.GreaterOrEqual(note.yMin,nameRect.yMax);
                        entry.value="Le Pré d’Iris";
                        yield return null;
                        var submit=Touch(root,"valider").worldBound;
                        var cancel=Touch(root,"annuler").worldBound;
                        Assert.GreaterOrEqual(nameRect.yMin,usable.yMin);
                        Assert.LessOrEqual(cancel.yMax,size.y*(1-.435f)+1);
                        Assert.IsFalse(nameRect.Overlaps(submit));
                        Assert.IsFalse(cancel.Overlaps(submit));
                        Debug.Log($"SNOWLIFT ENCOCHE {size} étape {stage}, {usable}, nom {nameRect}, confirmer {submit}, annuler {cancel}.");
                        hud.Back();
                        hud.PreviewInsets(null);
                        yield return null;
                    }
                    host.StationName = new string('W', 18);
                    hud.ShowSettings();
                    yield return null;
                    yield return null;
                    Assert.IsNull(root.Q("sauver"), "La sauvegarde automatique ne doit pas nécessiter de bouton.");
                    Assert.IsNotNull(root.Q("son"));
                    Assert.IsNull(root.Q("bus-200"));
                    NoClipping(root);
                    Send(root.Q("son"));
                    Assert.IsFalse(host.MusicEnabled);
                    Assert.IsFalse(host.SoundEnabled);
                    Assert.AreEqual(.4f, host.MusicVolume, .001f);
                    Assert.AreEqual(.6f, host.SoundVolume, .001f);
                    Send(root.Q("renommer"));
                    yield return null;
                    var field = root.Q<TextField>("nom-station");
                    Assert.AreEqual(new string('W', 18), field.value);
                    foreach (var invalid in new[] { "   ", "<b>Prairie</b>", new string('a', 19) })
                    {
                        field.value = invalid;
                        Assert.IsFalse(root.Q("valider").focusable);
                        Assert.AreEqual(new string('W', 18), host.StationName);
                    }
                    field.value = "La Forêt";
                    Assert.IsTrue(root.Q("valider").focusable);
                    Send(root.Q("valider"));
                    Assert.AreEqual("La Forêt", host.StationName);
                    Assert.IsNotNull(root.Q("renommer"));
                    hud.Back();

                    host.Load(149999);
                    hud.Refresh();
                    hud.ShowBonus();
                    yield return null;
                    yield return null;
                    Assert.IsFalse(root.Q("confirmer-bonus").focusable);
                    var disabledBuy = root.Q("confirmer-bonus");
                    Assert.AreEqual("Activer le bonus", disabledBuy.Q<Label>(className: "action-copy").text);
                    Assert.IsTrue(disabledBuy.ClassListContains("muted"));
                    var shownCost = disabledBuy.Q<Label>(className: "quote-cost");
                    Assert.AreEqual(HudText.Cents(150000), shownCost.text);
                    Assert.AreNotEqual(DisplayStyle.None, shownCost.resolvedStyle.display);
                    hud.Back();
                    host.Load(1000001);
                    hud.Refresh();
                    hud.ShowBonus();
                    yield return null;
                    yield return null;
                    Send(Touch(root, "confirmer-bonus"));
                    Assert.AreEqual(350001, host.Simulation.SpentCents);
                    Assert.AreEqual(18000, host.Simulation.BonusTicksLeft);
                    Assert.IsFalse(hud.ConfirmBonus());
                    hud.ShowBonus();
                    yield return null;
                    Assert.IsNull(root.Q("confirmer-bonus"));
                    Assert.AreEqual("10:00", root.Q<Label>(className: "bonus-clock-large").text);
                    hud.Back();
                    host.Load(0, true);
                    hud.Refresh();
                    hud.ShowBonus();
                    Assert.IsFalse(hud.BonusOpen);
                    Assert.IsFalse(hud.ConfirmBonus());
                    Assert.AreEqual(0, host.Simulation.SpentCents);
                }
                finally
                {
                    hud?.Dispose();
                    go.SetActive(false);
                    Object.Destroy(go);
                    panel.targetTexture = null;
                    Object.Destroy(panel);
                    target.Release();
                    Object.Destroy(target);
                }
                yield return null;
            }
        }
    }
}
#endif
