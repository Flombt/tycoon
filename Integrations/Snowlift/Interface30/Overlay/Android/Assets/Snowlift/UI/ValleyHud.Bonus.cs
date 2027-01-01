using System;
using UnityEngine.UIElements;
using static Snowlift.HudText;

namespace Snowlift
{
    /// Un seul devis par ouverture. La simulation reste propriétaire du prix,
    /// de la durée, du débit et du refus d'une confirmation périmée.
    public sealed class HudBonus
    {
        readonly StationSimulation owner;
        readonly StationSimulation.BonusQuote quote;
        readonly int season;
        bool used;

        public long OpeningBalanceCents { get; }
        public long PriceCents { get; }
        public bool StartedActive { get; }
        public bool Trial => owner.Unlimited;
        public bool Active => owner.BonusTicksLeft > 0;
        public long MissingCents => Math.Max(0, PriceCents - owner.CoinsCents);

        public HudBonus(StationSimulation sim)
        {
            owner = sim ?? throw new ArgumentNullException(nameof(sim));
            season = owner.Season;
            OpeningBalanceCents = owner.CoinsCents;
            StartedActive = Active;
            if (StartedActive) return;
            quote = owner.QuoteBonus();
            PriceCents = quote.PriceCents;
        }

        public bool CanConfirm(StationSimulation current) =>
            !used && !StartedActive && !Active && current == owner && owner.Season == season &&
            !owner.Pending && owner.CanBuyBonus(quote);

        public bool TryConfirm(StationSimulation current)
        {
            if (!CanConfirm(current)) return false;
            used = true;
            if (owner.BuyBonus(quote)) return true;
            used = false;
            return false;
        }

        public void Dismiss() => used = true;

        // Le dernier tick payé doit encore afficher une seconde restante.
        public static int Seconds(int ticks) => ticks <= 0 ? 0 : 1 + (ticks - 1) / Balance.Hz;
        public static string Clock(int seconds) => (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
    }

    public sealed partial class ValleyHud
    {
        HudBonus bonus;
        public event Action BonusActivated;
        public bool BonusOpen => page == Page.Bonus;

        void ClearBonus()
        {
            bonus?.Dismiss();
            bonus = null;
        }

        public void ShowBonus()
        {
            if (host.Stage < 14 || host.Simulation != sim || sim.Season != season || BonusOpen) return;
            bool active = sim.BonusTicksLeft > 0;
            if (!active && !sim.BonusOfferOpen) return;
            Open(Page.Bonus, HudSymbol.Bonus, active ? "BONUS ACTIF" : StationSimulation.BonusMinutes + " MIN DE JEU",
                active ? "Recettes doublées" : "Doubler les recettes");
            sheet.AddToClassList("bonus-sheet");
            bonus = new HudBonus(sim);
            if (active) BuildBonusTimer();
            else BuildBonusQuote();
            draw?.Invoke();
        }

        void ReopenBonus()
        {
            if (!BonusOpen) return;
            Close(true);
            ShowBonus();
        }

        void BuildBonusTimer()
        {
            var card = Box(body, "bonus-panel");
            var timer = Box(card, "bonus-countdown");
            Icon(timer, HudSymbol.Timer, 28);
            var remaining = Text(timer, "", "bonus-clock-large");
            var track = Box(card, "duration-track");
            var fill = Box(track, "duration-fill");
            draw = () =>
            {
                int ticks = sim.BonusTicksLeft;
                bool running = ticks > 0;
                remaining.text = HudBonus.Clock(HudBonus.Seconds(ticks));
                fill.style.width = Length.Percent(100f * ticks / sim.ActiveBonusDuration);
                eyebrow.text = running ? "BONUS ACTIF" : "BONUS TERMINÉ";
                title.text = running ? "Recettes doublées" : "Temps écoulé";
            };
        }

        void BuildBonusQuote()
        {
            var status = Text(body, "", "note");
            var confirm = Button(sheet, "confirmer-bonus", "buy", "", () => ConfirmBonus());
            confirm.AddToClassList("bonus-buy");
            var action = Text(confirm.Face, "Activer le bonus", "action-copy");
            var row = Box(confirm.Face, "quote-price");
            Icon(row, HudSymbol.Coin, 22);
            string price = Cents(bonus.PriceCents);
            var cost = Text(row, price, "quote-cost");
            cost.EnableInClassList("big-number", price.Length > 16);
            var retry = ActionButton("actualiser-bonus", "Revoir le prix", ReopenBonus);
            draw = () =>
            {
                bool canBuy = bonus.CanConfirm(host.Simulation);
                bool shortfall = bonus.MissingCents > 0;
                bool expired = !sim.BonusOfferOpen;
                bool stale = expired || (!canBuy && !sim.Pending && !shortfall);
                confirm.Available = canBuy;
                action.text = "Activer le bonus";
                confirm.tooltip = "Activer le bonus pendant " + StationSimulation.BonusMinutes + " minutes, " + price + " pièces";
                Visible(confirm, !stale);
                Visible(retry, stale && !expired);
                Visible(status, stale);
                status.AddToClassList("error");
                status.text = stale ? "Cette offre n’est plus disponible." : "";
            };
        }

        public bool ConfirmBonus()
        {
            if (!BonusOpen || bonus == null || !bonus.TryConfirm(host.Simulation))
            {
                dirty = true;
                return false;
            }
            // Ne pas mélanger à l’écran une ancienne vente avec la première vente doublée.
            BonusActivated?.Invoke();
            recent[Profile] = new Recent { bonus = true, amount = bonus.PriceCents };
            Close();
            ShowMessage("Recettes doublées pour " + StationSimulation.BonusMinutes + " min");
            Refresh();
            return true;
        }
    }
}
