// Boutique, boost, retour d'absence, offres : port de js/ui/commerce.js.
// Aucun paiement, aucune régie publicitaire : les « vidéos » sont des démonstrations locales, et c'est écrit dessus.
using System;
using System.Linq;
using static Usine.Fmt;

namespace Usine
{
    public static class Modals
    {
        static string Offer(string art, string head, string note, string button) => $"<div class='offer'><div class='art'>{Icon(art)}</div><div class='what'><strong>{head}</strong><small>{note}</small></div>{button}</div>";
        static string Center(string text) => $"<p class='center'>{text}</p>";
        static string Amount(string icon, string text) => $"<div class='amount'>{Icon(icon)}<strong>{text}</strong></div>";
        static string Go(string action, string text, string cls = "") => $"<button class='buy {cls}' do='{action}'><b>{text}</b></button>";
        static string Link(string action, string text) => $"<button class='link' do='{action}'><span>{text}</span></button>";

        static Leaf Boutique(FactorySession g, View view)
        {
            var w = g.state.wallet; long rate = g.StandardMinute, left = w.GiftLeft; string tab = view.tab ?? "pieces";
            string Tab(string key, string icon, string name) => $"<button class='tb {(tab == key ? "selected" : "")}' do='tab' key='{key}'>{Icon(icon)}<b>{name}</b></button>";
            string list = tab == "pieces"
                ? string.Concat(Wallet.Exchanges.Select((e, k) => Offer("coin", "+" + Money(rate * e.minutes), $"{e.minutes} min de revenus", $"<button class='plain teal' do='exchange' index='{k}' rate='{rate}' {(w.gems < e.gems ? "disabled" : "")}>{Icon("gem")}<b>{e.gems}</b></button>")))
                : Offer("gift", $"+{Wallet.Daily} joyaux", w.GiftReady ? "Cadeau du jour" : left < 0 ? "Déjà reçu aujourd’hui" : $"Encore {Duration(left)} de jeu", $"<button class='plain teal' do='gift' {(w.GiftReady ? "" : "disabled")}><b>Prendre</b></button>")
                    + (g.unlimited && !g.showcase ? string.Concat(Wallet.Packs.Select((p, k) => Offer("gem", $"+{p.gems} joyaux", "Essai, sans paiement", $"<button class='plain teal' do='pack' index='{k}'><b>Ajouter</b></button>"))) : "");
            return new Leaf { title = "Boutique", side = $"<div class='gems2'>{Icon("gem")}<b>{Money(w.gems)}</b></div>", html = $"<div class='tabs'>{Tab("pieces", "coin", "Pièces")}{Tab("joyaux", "gem", "Joyaux")}</div><div class='offers'>{list}</div>" };
        }

        static Leaf Boost(FactorySession g, View view)
        {
            double left = g.BoostLeft / 30.0; var q = view.quote; bool on = left > 0;
            return new Leaf
            {
                title = "Gains ×2", html = Amount("bolt", on ? Duration(left) : "30 min") + Center(on ? "Chaque vente rapporte le double." : "Chaque vente rapportera le double."),
                foot = on || q == null ? "" : $"<button class='buy {(g.CanBoost(q) ? "" : "grey")}' do='boost'><b>Activer</b><div class='lot'>{Icon("coin")}<b>{Money(q.price)}</b></div></button>"
            };
        }

        static Leaf Retour(FactorySession g)
        {
            var w = g.state.wallet; long triple = w.TriplePrice;
            return new Leaf
            {
                title = "Bon retour", locked = true,
                html = Center($"L'usine a tourné {Duration(w.absenceSeconds)}") + Amount("coin", "+" + Money(w.baseCash))
                + $"<div class='pair'><button class='plain yellow' do='video' then='double'>{Icon("film")}<div class='col'><b>×2</b><small>Vidéo démo</small></div></button><button class='plain teal' do='collect' mult='3' {(w.gems < triple ? "disabled" : "")}><b>×3</b>{Icon("gem")}<b>{triple}</b></button></div>",
                foot = "<button class='buy' do='collect' mult='1'><b>Garder mes gains</b></button>"
            };
        }

        static Leaf Offre(FactorySession g)
        {
            var w = g.state.wallet; bool prime = w.offer == "prime";
            return new Leaf
            {
                title = prime ? "Commande spéciale" : "Car de clients", html = Amount(prime ? "coin" : "queue", prime ? "+" + Money(w.offerCash) : "50 clients") + Center(prime ? "Un transporteur paie comptant." : "Ils viennent acheter une voiture, l’un après l’autre."),
                foot = $"<button class='buy' do='video' then='offer'>{Icon("film")}<b>Vidéo démo</b></button>" + Link("dismiss", "Laisser passer")
            };
        }

        static Leaf Video(View view) => new Leaf
        {
            title = "Vidéo démo", locked = true, foot = Link("cancel-video", "Annuler"),
            html = $"<div class='screen'>{Icon("cars", "drive")}</div><div class='gauge film'><i style='width:{Math.Min(100, view.age / view.length * 100).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)}%'/></div>" + Center("Aucune publicité n'est branchée.")
        };

        public static Leaf Of(View v, FactorySession g) => v.name switch
        {
            "boutique" => Boutique(g, v), "boost" => Boost(g, v), "retour" => Retour(g), "offre" => Offre(g), "video" => Video(v),
            "nom" => new Leaf { title = "Nom de l'usine", html = $"<input id='name' class='field' maxlength='22' value='{Escape(g.state.name ?? g.site.title)}'/>", foot = Go("set-name", "Valider") },
            "recommencer" => new Leaf { title = "Recommencer l'usine ?", html = Center($"Bâtiments, améliorations, terrains, parc, pièces, objectifs, réputation et millésime repartent de zéro. Les {Money(g.state.wallet.gems)} joyaux{(g.BoostLeft > 0 ? ", les gains ×2 en cours" : "")} et les réglages restent."), foot = Go("reset-yes", "Recommencer", "red") + Link("close-modal", "Annuler") },
            "millesime" => new Leaf { title = $"Millésime {g.state.season + 2}", html = Amount("trophy", $"+{(g.state.season + 1) * g.site.incomePercent}\u202f%") + Center("de revenus au total, pour toujours.") + Center($"Bâtiments, améliorations, terrains, parc et pièces repartent de zéro, et tout coûte un peu plus cher sur les nouveaux terrains. Les joyaux, le carnet{(g.BoostLeft > 0 ? ", la réputation et les gains ×2 en cours" : " et la réputation")} restent."), foot = Go("season-yes", "Lancer le millésime") + Link("close-modal", "Pas maintenant") },
            "ailleurs" => new Leaf { title = "Partie ouverte ailleurs", locked = true, html = Center("Cette usine tourne dans une autre fenêtre. Une seule fenêtre peut l’enregistrer."), foot = Go("take-over", "Continuer ici") },
            "panne" => new Leaf { title = "Sauvegarde illisible", locked = true, html = Center(Escape(v.message)), foot = Go("fresh-start", "Nouvelle partie") },
            _ => throw new ArgumentException("Fenêtre inconnue : " + v.name)
        };
    }
}
