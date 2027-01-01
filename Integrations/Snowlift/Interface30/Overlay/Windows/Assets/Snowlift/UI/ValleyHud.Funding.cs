using System;
using UnityEngine;
using UnityEngine.UIElements;
using static Snowlift.HudText;

namespace Snowlift
{
    public sealed partial class ValleyHud
    {
        Action JournalBudget()
        {
            var card = Box(body, "funding");
            card.name = "budget-projet";
            var a = BudgetLine(card);
            var b = BudgetLine(card);
            return () =>
            {
                var plan = new HudInvestment(sim);
                Visible(card, plan.Visible);
                if (!plan.Visible) return;
                a(plan.Next);
                b(plan.Alternative);
            };
        }

        Action<Offer> BudgetLine(VisualElement parent)
        {
            var slot = Box(parent, "funding-slot");
            var row = Box(slot, "funding-row");
            var title = Text(row, "", "funding-name");
            Icon(row, HudSymbol.Coin, 18);
            var price = Text(row, "", "funding-price");
            Box(row, "grow");
            var left = Text(row, "", "funding-left");
            var bar = Box(Box(slot, "funding-track"), "funding-bar");
            return offer =>
            {
                Visible(slot, offer.PriceCents > 0);
                if (offer.PriceCents <= 0) return;
                title.text = HudInvestment.Name(offer.Facility);
                price.text = Cents(offer.PriceCents);
                left.text = offer.CanBuy ? "Disponible" : "";
                Visible(left, offer.CanBuy);
                left.EnableInClassList("funded", offer.CanBuy);
                bar.style.width = Length.Percent(100 * Mathf.Clamp01((float)sim.CoinsCents/offer.PriceCents));
            };
        }
    }
}
