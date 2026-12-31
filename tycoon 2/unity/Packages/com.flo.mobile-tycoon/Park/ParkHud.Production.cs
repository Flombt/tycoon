using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon.Park
{
    // Goods made and used by the buildings. Pictures and one number, never a sentence.
    public sealed partial class ParkHud
    {
        sealed class Store
        {
            public VisualElement Card, Fill;
            public Label Count;
            public int Shown = -1, Room = -1;
        }

        static HudSymbol GoodSymbol(GoodSpec g) => g.icon switch { "vapeur" => HudSymbol.Steam, "couleur" => HudSymbol.Tint, _ => HudSymbol.Cloud };

        Store[] stores = Array.Empty<Store>();
        VisualElement storeColumn;
        readonly List<VisualElement> shortages = new List<VisualElement>();
        float[] shortSince = Array.Empty<float>();

        // One pill per good, at the top left, from the first building that makes it.
        void BuildStores()
        {
            var goods = Site.goods;
            storeColumn = Box(top, "stores");
            storeColumn.name = "reserves";
            stores = new Store[goods.Length];
            for (int i = 0; i < goods.Length; i++)
            {
                var s = stores[i] = new Store { Card = Box(storeColumn, "store") };
                s.Card.name = "reserve-" + goods[i].id;
                Icon(s.Card, GoodSymbol(goods[i]), 24).SetAccent(ParkTools.Hex(goods[i].color));
                var side = Box(s.Card, "store-side");
                s.Count = Text(side, "", "store-count");
                s.Fill = Box(Box(side, "store-gauge"), "store-fill");
                s.Fill.style.backgroundColor = Color.Lerp(ParkTools.Hex(goods[i].color), new Color(.09f, .2f, .29f), .22f);
                Visible(s.Card, false);
            }
        }

        void DrawStores()
        {
            for (int i = 0; i < stores.Length; i++)
            {
                var s = stores[i];
                bool known = Sim.Known(i);
                Visible(s.Card, known);
                if (!known) continue;
                int count = Sim.Stock(i), room = Sim.Room(i);
                if (count == s.Shown && room == s.Room) continue;
                s.Shown = count;
                s.Room = room;
                s.Count.text = count.ToString();
                s.Fill.style.width = Length.Percent(100f * Mathf.Clamp01((float)count / Mathf.Max(1, room)));
                s.Card.EnableInClassList("empty", count == 0);
                s.Card.EnableInClassList("full", count >= room);
            }
        }

        // An idle workshop shows what it is waiting for, above its roof.
        void DrawShortages(Camera lens)
        {
            int shown = 0;
            if (Site.goods.Length > 0 && FreeMap && !Market.Blocking && root.panel != null && host.View.Width < 70)
            {
                if (shortSince.Length != Site.facilities.Length) { shortSince = new float[Site.facilities.Length]; Array.Fill(shortSince, -1); }
                for (int i = 0; i < Site.facilities.Length; i++)
                {
                    bool missing = Sim.State.facilities[i].level > 0 && !Sim.Building(i) && !Sim.Supplied(i) && Sim.Active(i) == 0 && Sim.Waiting(i) == 0;
                    if (!missing) { shortSince[i] = -1; continue; }
                    if (shortSince[i] < 0) shortSince[i] = Time.unscaledTime;
                    if (Time.unscaledTime - shortSince[i] < 2.5f) continue;      // a delivery on its way is not a shortage
                    var at = host.World.Head(i);
                    if (lens.WorldToViewportPoint(at).z <= 0) continue;
                    var p = Point(lens, at);
                    if (p.x < 20 || p.x > baseLayer.layout.width - 20 || p.y < 120 || p.y > baseLayer.layout.height - 80) continue;
                    if (shown == shortages.Count)
                    {
                        var badge = new VisualElement { pickingMode = PickingMode.Ignore, name = "manque" };
                        badge.AddToClassList("shortage");
                        baseLayer.Insert(0, badge);
                        shortages.Add(badge);
                    }
                    var b = shortages[shown++];
                    int good = Sim.Takes(i);
                    if (!(b.userData is int was) || was != good)
                    {
                        b.userData = good;
                        b.Clear();
                        Icon(b, GoodSymbol(Site.goods[good]), 24).SetAccent(ParkTools.Hex(Site.goods[good].color));
                    }
                    b.style.translate = new Translate(p.x - 18, p.y - 40, 0);
                    Visible(b, true);
                }
            }
            for (int i = shown; i < shortages.Count; i++) Visible(shortages[i], false);
        }

        // What a visit uses, an arrow, what it makes: read at a glance under the name.
        VisualElement[] recipeNeeds = Array.Empty<VisualElement>();

        void Recipe(int facility)
        {
            recipeNeeds = Array.Empty<VisualElement>();
            int takes = Sim.Takes(facility), gives = Sim.Gives(facility);
            if (takes < 0 && gives < 0) return;
            var f = Site.facilities[facility];
            var line = Box(rankLine, "recipe");
            line.name = "recette";
            void Goods(int good, int count, List<VisualElement> into)
            {
                for (int k = 0; k < count; k++)
                {
                    var icon = Icon(line, GoodSymbol(Site.goods[good]), 21);
                    icon.SetAccent(ParkTools.Hex(Site.goods[good].color));
                    if (k > 0) icon.style.marginLeft = -7;
                    into?.Add(icon);
                }
            }
            var needs = new List<VisualElement>();
            if (takes >= 0) Goods(takes, f.takesCount, needs);
            Icon(line, takes >= 0 ? HudSymbol.Arrow : HudSymbol.Plus, 13).AddToClassList("recipe-arrow");
            if (gives >= 0) Goods(gives, f.givesCount, null); else Icon(line, HudSymbol.Coin, 19);
            recipeNeeds = needs.ToArray();
        }

        void DrawRecipe(int facility)
        {
            bool ready = Sim.Supplied(facility);
            foreach (var icon in recipeNeeds) icon.style.opacity = ready ? 1 : .35f;
        }
    }
}
