package com.flo.tycoon.notifications;

import java.time.Instant;
import java.util.HashMap;
import java.util.HashSet;
import java.util.Map;
import java.util.Set;
import java.util.TimeZone;

public final class ReminderPolicyTest {
    private static final TimeZone PARIS = TimeZone.getTimeZone("Europe/Paris");
    private static final long DUE = Instant.parse("2026-07-14T16:30:00Z").toEpochMilli();
    private static final long HOUR = 3_600_000L;

    private static void need(boolean condition, String message) {
        if (!condition) throw new AssertionError(message);
    }

    private static void quota() {
        Set<String> shown = new HashSet<>();
        need(ReminderPolicy.recordDelivery(shown, "carriere", "piste-noire"), "Premier rappel");
        need(!ReminderPolicy.recordDelivery(shown, "carriere", "piste-noire"), "Doublon du profil");
        need(ReminderPolicy.recordDelivery(shown, "profil-2", "piste-noire"), "Second profil");
        need(!ReminderPolicy.recordDelivery(shown, "carriere", "autre-piste"), "Troisième rappel");
        need(shown.size() == 2, "Un rappel refusé ne modifie pas le quota");
    }

    private static void civilDay() {
        long midnight = Instant.parse("2026-07-14T22:00:00Z").toEpochMilli();
        String before = ReminderPolicy.dayKey(midnight - 1, PARIS);
        String after = ReminderPolicy.dayKey(midnight, PARIS);
        need("shown-2026-07-14".equals(before) && "shown-2026-07-15".equals(after),
                "Minuit local, deux heures avant minuit UTC");

        Map<String, Set<String>> history = new HashMap<>();
        Set<String> previousDay = history.computeIfAbsent(before, key -> new HashSet<>());
        need(ReminderPolicy.recordDelivery(previousDay, "carriere", "piste-noire"), "Rappel du premier jour");
        need(ReminderPolicy.recordDelivery(previousDay, "carriere", "autre-piste"), "Quota consommé");
        Set<String> nextDay = history.computeIfAbsent(after, key -> new HashSet<>());
        need(ReminderPolicy.recordDelivery(nextDay, "carriere", "piste-noire"), "Nouveau jour civil");
        need(!ReminderPolicy.recordDelivery(history.get(before), "profil-2", "piste-noire"),
                "Le quota du jour précédent reste consommé si l'horloge y revient");
    }

    private static void deliveryWindow() {
        need(ReminderPolicy.remainingDelivery(DUE - 1, DUE, PARIS.getID(), PARIS, true) == 0,
                "Aucun envoi avant 18 h 30 locales");
        need(ReminderPolicy.remainingDelivery(DUE, DUE, PARIS.getID(), PARIS, true) == HOUR,
                "Créneau ouvrant une heure");
        need(ReminderPolicy.remainingDelivery(DUE + HOUR - 1, DUE, PARIS.getID(), PARIS, true) == 1,
                "Dernière milliseconde de la fenêtre");
        need(ReminderPolicy.remainingDelivery(DUE + HOUR, DUE, PARIS.getID(), PARIS, true) == 0,
                "Fenêtre fermée à 19 h 30 locales");
        need(ReminderPolicy.remainingDelivery(DUE, DUE, PARIS.getID(),
                TimeZone.getTimeZone("Europe/Berlin"), true) == 0, "Rappel planifié dans un ancien fuseau");
        need(ReminderPolicy.remainingDelivery(DUE, DUE, PARIS.getID(), PARIS, false) == 0,
                "Rappel bloqué lorsque l'autorisation manque");
    }

    private static void route() {
        long expires = ReminderPolicy.expiresAt(DUE);
        need(ReminderPolicy.matchesToken("courant", "courant"), "Jeton courant reconnu");
        need(!ReminderPolicy.matchesToken("ancien", "courant"), "Ancien jeton refusé");
        need(!ReminderPolicy.matchesToken("courant", null), "Jeton déjà consommé ou annulé");
        need(!ReminderPolicy.matchesToken(null, null), "Aucun jeton");
        need(ReminderPolicy.canOpen(expires - 1, expires, "carriere", "piste-noire", true),
                "Dernier toucher valide");
        need(!ReminderPolicy.canOpen(expires, expires, "carriere", "piste-noire", true),
                "Toucher expiré");
        need(!ReminderPolicy.canOpen(DUE, expires, "carriere", "piste-noire", false),
                "Rappels désactivés après l'envoi");
        need(!ReminderPolicy.canOpen(DUE, expires, "carriere", "", true), "Destination absente");
    }

    public static void main(String[] args) {
        switch (args[0]) {
            case "quota": quota(); break;
            case "jour": civilDay(); break;
            case "fenetre": deliveryWindow(); break;
            case "route": route(); break;
            default: throw new IllegalArgumentException(args[0]);
        }
    }
}
