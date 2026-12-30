package com.flo.tycoon.notifications;

import java.text.SimpleDateFormat;
import java.util.Date;
import java.util.Locale;
import java.util.Set;
import java.util.TimeZone;

final class ReminderPolicy {
    private static final int MAX_PER_DAY = 2;
    private static final long WINDOW_MILLIS = 3_600_000L;

    private ReminderPolicy() { }

    static boolean hasDestination(String profile, String destination) {
        return profile != null && !profile.isEmpty() && destination != null && !destination.isEmpty();
    }

    static boolean matchesToken(String received, String stored) {
        return received != null && received.equals(stored);
    }

    static long expiresAt(long due) {
        return due + WINDOW_MILLIS;
    }

    static long remainingDelivery(long now, long due, String scheduledZone, TimeZone zone, boolean enabled) {
        if (!enabled || now < due || !zone.getID().equals(scheduledZone)) return 0L;
        return Math.max(0L, expiresAt(due) - now);
    }

    static String dayKey(long now, TimeZone zone) {
        SimpleDateFormat format = new SimpleDateFormat("yyyy-MM-dd", Locale.ROOT);
        format.setTimeZone(zone);
        return "shown-" + format.format(new Date(now));
    }

    static boolean recordDelivery(Set<String> shown, String profile, String destination) {
        return hasDestination(profile, destination) && shown.size() < MAX_PER_DAY
                && shown.add(profile.length() + ":" + profile + destination);
    }

    static boolean canOpen(long now, long expires, String profile, String destination, boolean enabled) {
        return enabled && now < expires && hasDestination(profile, destination);
    }
}
